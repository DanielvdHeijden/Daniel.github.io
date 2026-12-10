# Dockerfile voor de React-frontend. Bouwcontext: de map frontend/ (docker build frontend).

# 1. Bouwen met Node: npm ci installeert precies de versies uit package-lock.json,
#    npm run build maakt de productiebuild in dist/.
FROM node:22-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npm run build

# 2. Uitleveren met Nginx: alleen de gebouwde bestanden, geen Node of node_modules.
#    nginx-unprivileged draait niet als root en luistert op poort 8080.
FROM nginxinc/nginx-unprivileged:stable-alpine
# Bij het starten vult Nginx ${API_URL} in dit template in (zie nginx/default.conf.template).
COPY nginx/default.conf.template /etc/nginx/templates/default.conf.template
COPY --from=build /app/dist /usr/share/nginx/html
ENV API_URL=http://api:8080
EXPOSE 8080
