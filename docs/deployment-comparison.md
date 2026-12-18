# Deployment comparison

**Draft for the course report.** Prices below are illustrative compute-only comparisons, not a quote. AWS figures use Linux/x86 in US East (N. Virginia), 730 hours/month, checked 18 December 2026. PostgreSQL, storage, public IP, network egress, logs, backups, load balancers, taxes, and support are excluded, so the complete system costs more.

| Option | Illustrative monthly compute cost | Scaling | Main risks/trade-offs |
|---|---:|---|---|
| Local Docker Compose | No cloud compute charge; hardware, electricity, internet, and operator time are the costs. | Scale by increasing local resources or running more containers manually. | One host is a single point of failure; public access, backups, updates, and monitoring are team responsibilities. Best for development and the course demo. |
| AWS EC2 `t3.small` VM running Compose | `$0.0209/hour × 730 = about $15.26/month` for the VM compute. | Vertical resize or add instances and configure a load balancer/database replication. | Team maintains OS, Docker, patching, PostgreSQL, backups, security groups, and recovery. Sustained high CPU may incur extra T3 credit charges. |
| AWS ECS on Fargate, 1 API task at 0.5 vCPU/1 GB | Pricing is per requested vCPU and memory while task runs. Using public us-east-1 Linux/x86 rates of `$0.04048/vCPU-hour` and `$0.004445/GB-hour`: `(0.5×0.04048 + 1×0.004445)×730 ≈ $18.02/month` for one always-on task. | Add tasks and autoscale without managing VM hosts; can vary task count with demand. | Higher platform complexity and additional ALB, logs, networking, and database costs. One task is still a single point of failure; two always-on tasks double task compute. |

## Recommendation for this project

Use local Compose for routine development and the assessed demo because it is reproducible and lowest cost. If a cloud comparison is required, EC2 is the simplest low-cost move for the current one-container API plus PostgreSQL Compose stack; Fargate is the stronger managed-container option if the team can configure networking, service health, secrets, and a managed PostgreSQL database. Neither cloud option should be called production-ready until authentication, authorization, backups, monitoring, and recovery are implemented.

## Pricing assumptions and references

- AWS lists `t3.small` at `$0.0209/hour` for Linux/Unix in US East (N. Virginia): [EC2 T3 pricing](https://aws.amazon.com/ec2/instance-types/t3/).
- Fargate charges by requested vCPU, memory, OS, architecture, and storage; Linux tasks have per-second billing with a one-minute minimum. The official US East example gives `$0.000011244/vCPU-second` and `$0.000001235/GB-second`, equivalent to about `$0.04048/vCPU-hour` and `$0.004446/GB-hour`: [Fargate pricing](https://aws.amazon.com/fargate/pricing/). Recalculate with the [AWS Pricing Calculator](https://calculator.aws/) for the selected region and configuration before submission.
- RDS cost depends on region, instance class, deployment mode, storage, I/O, backups, and data transfer: <https://aws.amazon.com/rds/postgresql/pricing/>.
