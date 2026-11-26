export default defineEventHandler((event) => {
  const config = useRuntimeConfig();
  const base = (config.apiInternalBase || 'http://localhost:8080').replace(/\/$/, '');
  const target = `${base}${event.path}`;
  return proxyRequest(event, target);
});
