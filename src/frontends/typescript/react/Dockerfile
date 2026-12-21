FROM mcr.microsoft.com/dotnet/sdk:11.0 AS contracts
WORKDIR /src
COPY dotnet-tools.json ./
COPY contracts/ contracts/
RUN dotnet tool restore && dotnet tool run nswag run contracts/nswag.json

FROM node:24.18.0-bookworm-slim AS base
WORKDIR /app

FROM base AS build
COPY package.json package-lock.json ./
COPY tsconfig.base.json tsconfig.node-next.json ./
COPY src/api/typescript/ src/api/typescript/
COPY --from=contracts /src/src/api/typescript/apiContracts.d.ts src/api/typescript/apiContracts.d.ts
COPY src/domains/typescript/ src/domains/typescript/
COPY src/libraries/web-ui/ src/libraries/web-ui/
COPY src/frontends/typescript/react/ src/frontends/typescript/react/
RUN npm ci --workspace=kizamu-frontend-react
ARG GOOGLE_CLIENT_ID
ENV VITE_GOOGLE_CLIENT_ID=$GOOGLE_CLIENT_ID
ARG VITE_ENVIRONMENT_NOTICE
RUN npm run build --workspace=kizamu-frontend-react

FROM base AS dependencies
COPY package.json package-lock.json ./
COPY src/domains/typescript/package.json src/domains/typescript/package.json
COPY src/libraries/web-ui/package.json src/libraries/web-ui/package.json
COPY src/frontends/typescript/react/package.json src/frontends/typescript/react/package.json
RUN npm ci --omit=dev --workspace=kizamu-frontend-react

FROM base
ENV NODE_ENV=production
COPY --from=dependencies /app/node_modules/ node_modules/
COPY --from=dependencies /app/src/ src/
COPY --from=build /app/src/frontends/typescript/react/dist/ src/frontends/typescript/react/dist/
COPY --from=build /app/src/frontends/typescript/react/server.mjs src/frontends/typescript/react/server.mjs
USER node
EXPOSE 3000
CMD ["node", "src/frontends/typescript/react/server.mjs"]
