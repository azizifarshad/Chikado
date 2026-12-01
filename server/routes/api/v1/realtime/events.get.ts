export default defineEventHandler(async (event) => {
  const config = useRuntimeConfig();
  const base = (config.apiInternalBase || 'http://localhost:8080').replace(/\/$/, '');
  const target = `${base}${event.path}`;

  const controller = new AbortController();
  const req = event.node.req;
  const res = event.node.res;

  req.setTimeout(0);
  res.setTimeout(0);
  res.on('close', () => controller.abort());

  const headers: Record<string, string> = {
    accept: 'text/event-stream',
  };
  const cookie = getRequestHeader(event, 'cookie');
  if (cookie) headers.cookie = cookie;
  const authorization = getRequestHeader(event, 'authorization');
  if (authorization) headers.authorization = authorization;

  let upstream: Response;
  try {
    upstream = await fetch(target, {
      method: 'GET',
      headers,
      signal: controller.signal,
    });
  } catch (err) {
    if (controller.signal.aborted) return;
    throw createError({ statusCode: 502, statusMessage: 'Bad Gateway', cause: err });
  }

  if (!upstream.ok || !upstream.body) {
    setResponseStatus(event, upstream.status);
    return await upstream.text().catch(() => '');
  }

  setResponseStatus(event, 200);
  setResponseHeader(event, 'Content-Type', 'text/event-stream; charset=utf-8');
  setResponseHeader(event, 'Cache-Control', 'no-cache, no-store, no-transform');
  setResponseHeader(event, 'Connection', 'keep-alive');
  setResponseHeader(event, 'X-Accel-Buffering', 'no');
  res.flushHeaders();

  const reader = upstream.body.getReader();
  try {
    while (true) {
      const { value, done } = await reader.read();
      if (done || res.writableEnded || res.destroyed) break;
      if (value && value.byteLength > 0) {
        res.write(Buffer.from(value));
      }
    }
  } catch {
    // Ignore abort/disconnect errors when the browser closes the SSE stream.
  } finally {
    controller.abort();
    if (!res.writableEnded) {
      res.end();
    }
  }
});
