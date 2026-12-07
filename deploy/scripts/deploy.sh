#!/usr/bin/env bash
set -euo pipefail

echo "==> SiteForge Website Builder Production Deployment"

if [ ! -f ".env" ]; then
  echo "ERROR: .env file not found. Copy .env.example to .env and configure production secrets first."
  exit 1
fi

echo "==> Pulling latest images (if configured) and building containers..."
docker compose -f docker-compose.prod.yml up -d --build --remove-orphans

echo "==> Waiting for API readiness (/health/ready)..."
for i in $(seq 1 30); do
  if curl -fsS http://localhost/health/ready > /dev/null 2>&1; then
    echo "==> Deployment healthy!"
    echo "    Web Studio:  http://localhost/"
    echo "    Swagger UI:  http://localhost/swagger"
    echo "    gRPC (h2c):  localhost:80 (websitebuilder.v1.WebsiteBuilderGrpc)"
    echo "    Health API:  http://localhost/health/ready"
    exit 0
  fi
  echo "    Waiting for SQL Server, Redis & API... ($i/30)"
  sleep 5
done

echo "ERROR: API failed to become ready in time. Check logs with: docker compose -f docker-compose.prod.yml logs api"
exit 1
