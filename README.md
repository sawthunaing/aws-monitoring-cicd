# AWS Monitoring & CI/CD Platform

An end-to-end DevOps platform on AWS: infrastructure provisioned with **CloudFormation**, configured with **Ansible**, monitored with **Prometheus + Grafana**, and continuously deployed through a **GitLab CI/CD** pipeline that ships a **.NET 8** application to EC2.

Built and debugged entirely hands-on on real AWS infrastructure — not just written.

---

## Architecture

```
                          ┌─────────────────────────────────────────────┐
   Developer ──git push──▶│  GitLab Server (EC2, Docker)                 │
                          └───────────────────┬─────────────────────────┘
                                              │ triggers pipeline
                                              ▼
                          ┌─────────────────────────────────────────────┐
                          │  GitLab Runner (Ansible Control Node)        │
                          │  build .NET → EF migration bundle → deploy   │
                          └───────┬──────────────────────┬──────────────┘
                                  │ ansible              │ ansible
                                  ▼                      ▼
                          ┌──────────────┐       ┌──────────────┐
                          │  App Server  │──────▶│  DB Server   │
                          │ Kestrel:5000 │ MySQL │ MySQL 8.0    │
                          │ node_exporter│       │ mysqld_exp.  │
                          └──────┬───────┘       └──────┬───────┘
                                 │ metrics              │ metrics
                                 ▼                      ▼
                          ┌─────────────────────────────────────────────┐
                          │  Monitoring Server                           │
                          │  Prometheus · AlertManager · Grafana (public)│
                          └─────────────────────────────────────────────┘

   All infrastructure (VPC, subnets, security groups, 5x EC2) is defined in CloudFormation.
```

---

## What it does

- **Provisions** a full VPC with public subnet, internet gateway, security groups, and five EC2 instances from a single CloudFormation template.
- **Configures** every server with Ansible roles — installing and wiring Prometheus, Grafana, AlertManager, node_exporter, mysqld_exporter, MySQL, and the .NET runtime.
- **Monitors** infrastructure (CPU, memory, disk) and the database (connections, slow queries) plus **application metrics** (API response-time percentiles, request rate, and 5xx error rate) on provisioned Grafana dashboards.
- **Deploys** a .NET 8 Web API automatically on every `git push`: build → EF Core migration → Ansible deploy → Kestrel restart.
- **Alerts** on high CPU/memory, MySQL down, and rising slow-query rate via AlertManager.

---

## Tech stack

| Layer | Tools |
|-------|-------|
| Infrastructure as Code | AWS CloudFormation |
| Configuration management | Ansible (roles, handlers, templates, group_vars) |
| Monitoring | Prometheus, Grafana, AlertManager, node_exporter, mysqld_exporter |
| CI/CD | GitLab CE (self-hosted on EC2), GitLab Runner (shell executor) |
| Application | .NET 8 Web API, EF Core, MySQL 8.0 (Pomelo provider) |
| App metrics | prometheus-net.AspNetCore |
| Cloud | AWS (VPC, EC2, Security Groups, SSM) |

---

## Repository structure

```
.
├── cloudformation/
│   └── monitoring-lab.yml          # VPC + SGs + 5 EC2 instances (one stack)
├── ansible/
│   ├── site.yml                    # master playbook
│   ├── inventory/                  # hosts template (real hosts.ini gitignored)
│   └── roles/                      # common, node_exporter, prometheus,
│                                   # alertmanager, grafana, mysql, mysqld_exporter
└── dotnet-app/
    ├── Program.cs                  # Web API + Prometheus metrics middleware
    ├── Controllers/                # notes API + error-test endpoints
    ├── .gitlab-ci.yml              # build → deploy pipeline
    └── deploy/                     # Ansible roles for app deploy + EF migrations
```

---

## Monitoring dashboards

Five Grafana dashboards, all provisioned automatically by Ansible:

1. **CPU** — usage per host, by mode, load average
2. **Memory** — used %, used bytes, swap
3. **Storage** — disk used % per mount, free space, disk I/O
4. **MySQL** — connections, queries/sec, and slow queries/sec
5. **.NET API** — response-time percentiles (p50/p95/p99), request rate, and **5xx error rate** with threshold colouring

---

## CI/CD pipeline

The `.gitlab-ci.yml` defines two stages running on a shell-executor runner on the control node:

1. **build** — `dotnet publish`, generate an EF Core migration, and produce a self-contained migration bundle.
2. **deploy** — run an Ansible playbook that creates the database and least-privilege users, applies migrations with a dedicated migrator account, deploys the published app, and starts it under systemd.

Database credentials are injected from masked GitLab CI/CD variables, never committed.

---

## Engineering decisions

- **Separation of concerns** — CloudFormation provisions, Ansible configures, CI/CD deploys. Each layer is independently version-controlled and repeatable.
- **Least privilege** — the running app connects with a CRUD-only MySQL user; schema migrations use a separate DDL-capable account.
- **Security groups by reference** — exporter and database ports are opened only to the specific security group that needs them (SG-to-SG), not to CIDR ranges. Only Grafana and the app's public port are internet-facing.
- **Idempotency** — re-running the Ansible playbooks results in zero changes; configuration drift self-corrects.
- **Design-time vs runtime** — the EF model pins its server version so migrations can be generated in CI without a live database.

---

## Problems solved along the way

This project was debugged end-to-end on live infrastructure. A sample of issues diagnosed and fixed:

- Amazon Linux 2023 `curl` / `curl-minimal` package conflict, and MySQL not being in the default repos (added the official community repo).
- MySQL 8 password-validation policy rejecting weak passwords.
- `community.mysql` needing PyMySQL on the target host, and the collection installing per-user (declared it in `requirements.yml`, installed in CI).
- GitLab runner unable to resolve the server's internal hostname — fixed with a private `clone_url` override.
- EF migrations regenerating a new timestamp each run and colliding with an existing table — root-caused to migrations being treated as a build artifact instead of source.
- Right-sizing the monitoring and build servers via CloudFormation after `t3.micro` ran out of memory under Grafana and .NET builds.

---

## Deploy it yourself

```bash
# 1. Provision infrastructure
aws cloudformation create-stack \
  --stack-name monitoring-lab \
  --template-body file://cloudformation/monitoring-lab.yml \
  --parameters ParameterKey=KeyName,ParameterValue=YOUR_KEY \
               ParameterKey=MyIP,ParameterValue=YOUR.IP/32

# 2. Configure with Ansible (from the control node)
#    Copy inventory/hosts.ini.example to hosts.ini and fill in your values first.
ansible-galaxy collection install community.mysql
ansible-playbook site.yml

# 3. Push the app — GitLab CI builds and deploys it automatically
git push
```

---

## What I learned

Building this taught me how the layers of a modern deployment actually fit together — and break. The most valuable lessons came from debugging real failures: package managers, credential policies, network reachability, migration idempotency, and instance sizing. Writing the playbooks was the easy part; making them work reliably on real infrastructure was where the learning happened.
