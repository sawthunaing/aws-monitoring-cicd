# Ansible Monitoring Lab

Configures a Prometheus + Grafana + AlertManager monitoring stack across an
AWS lab provisioned by CloudFormation. Run from the **Ansible control server**.

## What it builds
| Group       | Host         | Roles applied                                  |
|-------------|--------------|------------------------------------------------|
| monitoring  | Server-4     | prometheus, alertmanager, grafana, node_exporter |
| db          | MySQL server | mysql, mysqld_exporter, node_exporter          |
| app         | App Server   | node_exporter                                  |
| file        | File Server  | node_exporter                                  |
| gitlab      | Srv-3 GitLab | node_exporter                                  |

node_exporter (CPU / RAM / storage) runs everywhere; mysqld_exporter
(slow queries, connections) runs on the DB host; Grafana is public-facing.

## Order of operations
1. CloudFormation builds the VPC + 5 managed EC2 instances + the control server.
2. Put the SSH key on the control server, fill in `inventory/hosts.ini`
   with the private IPs from the stack outputs.
3. Test reachability:  `ansible all -m ping`
4. Run everything:     `ansible-playbook site.yml`

## Useful runs
    ansible-playbook site.yml --tags monitoring   # just the stack
    ansible-playbook site.yml --limit db          # just the database host
    ansible-playbook playbooks/monitoring.yml      # Server-4 only

## Before going to production-ish
- Change every `ChangeMe_*` password in group_vars/
- Install the required collection: `ansible-galaxy collection install community.mysql amazon.aws`
- Lock Security Groups: exporter ports (9100/9104) and Prometheus (9090) open
  ONLY to the monitoring host; expose just Grafana (3000 or 80/443) publicly.

## Dashboards (provisioned automatically)
Grafana auto-loads these from /var/lib/grafana/dashboards into a "Lab" folder:
- cpu.json     - CPU usage % per host, by-mode, load average
- memory.json  - RAM used %, used bytes, swap
- storage.json - disk used % per mount, free space, disk I/O
- mysql.json   - MySQL up, connections, queries/sec, and slow queries/sec

CPU / RAM / storage dashboards include a $instance (Host) multi-select filter.

## Still TODO (intentionally left as skeletons)
- alertmanager: systemd unit + a real receiver (email/Slack/SNS)
- mysql: secure-installation / root password hardening
