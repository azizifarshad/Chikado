FROM node:22-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm install --no-audit --no-fund

COPY . .
ARG NUXT_APP_TARGET=web
ENV NUXT_APP_TARGET=$NUXT_APP_TARGET
RUN npm run build

FROM node:22-alpine AS runtime
WORKDIR /app

ARG NUXT_APP_TARGET=web
ENV NODE_ENV=production
ENV HOST=0.0.0.0
ENV PORT=3000
ENV NUXT_APP_TARGET=$NUXT_APP_TARGET
ENV NUXT_PUBLIC_APP_TARGET=$NUXT_APP_TARGET

COPY --from=build /app/.output ./.output
EXPOSE 3000

CMD ["node", ".output/server/index.mjs"]
