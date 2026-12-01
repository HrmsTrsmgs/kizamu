FROM node:24.18.0-bookworm-slim AS build
WORKDIR /app
COPY package.json package-lock.json ./
COPY tsconfig.base.json tsconfig.node-next.json ./
COPY src/domains/typescript/ src/domains/typescript/
COPY src/libraries/web-ui/ src/libraries/web-ui/
COPY src/frontends/react/ src/frontends/react/
RUN npm ci --workspace=kizamu-frontend-react
ARG GOOGLE_CLIENT_ID
ENV VITE_GOOGLE_CLIENT_ID=$GOOGLE_CLIENT_ID
RUN npm run build --workspace=kizamu-frontend-react

FROM node:24.18.0-bookworm-slim AS dependencies
WORKDIR /app
COPY package.json package-lock.json ./
COPY src/domains/typescript/package.json src/domains/typescript/package.json
COPY src/libraries/web-ui/package.json src/libraries/web-ui/package.json
COPY src/frontends/react/package.json src/frontends/react/package.json
RUN npm ci --omit=dev --workspace=kizamu-frontend-react

FROM node:24.18.0-bookworm-slim
WORKDIR /app
ENV NODE_ENV=production
COPY --from=dependencies /app/node_modules/ node_modules/
COPY --from=dependencies /app/src/ src/
COPY --from=build /app/src/frontends/react/dist/ src/frontends/react/dist/
COPY --from=build /app/src/frontends/react/server.mjs src/frontends/react/server.mjs
USER node
EXPOSE 3000
CMD ["node", "src/frontends/react/server.mjs"]
