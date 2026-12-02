# Build the Angular app, then serve it with nginx (which also proxies /api to the API container).
FROM node:20-alpine AS build
WORKDIR /app
COPY package*.json ./
RUN npm install
COPY . .
RUN npm run build

FROM nginx:1.27-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/shipment-erp/browser /usr/share/nginx/html
EXPOSE 80
