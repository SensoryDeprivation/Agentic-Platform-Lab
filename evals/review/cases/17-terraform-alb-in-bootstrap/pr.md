Closes #117

# feat: stable URL via a load balancer

## What

Adds an ALB in `infra/bootstrap` so the URL outlives each cluster.

## Acceptance criteria

- [x] The API has a stable public URL that survives cluster rebuilds
