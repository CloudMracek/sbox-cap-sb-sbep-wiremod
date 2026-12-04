#!/usr/bin/env python3
# Runs tools/smoke-scene.sh over every CapCatalog class grouped in families (<=12 per screenshot); output in /tmp/capsmoke/<family>.txt
import re, subprocess, sys, os
classes = open('/tmp/capclasses.txt').read().strip().split(',')
fam = [('gates', r'^stargate_|^floorchevron$|^bearing$|^gate_overloader$|^asuran_gate_weapon$|iris'),
       ('dhd', r'dhd|^sgc_|^control_panel$|^cap_console$|^destiny_console'),
       ('rings', r'^ring_'),
       ('turrets', r'^sg_turret|turret$|^stationary_railgun$|^staff_stationary$|^302turret$'),
       ('vehicles', r'^sg_vehicle|^puddle_jumper$|^malp$|^horizon$|jumper_button'),
       ('shields', r'shield|^cloaking|^tokra_|^tollan_'),
       ('ramps', r'ramp'),
       ('doors', r'door|^brazier$|^dakara|button|^ship_hangar'),
       ('bombs', r'nuke|bomb|^naq|^virus$|drone|^tac_|wraith|^kull|^dart|harvester|^staff_weapon'),
       ]
used = set(); groups = []
for name, rx in fam:
    m = [c for c in classes if c not in used and re.search(rx, c)]
    used.update(m); groups.append((name, m))
groups.append(('misc', [c for c in classes if c not in used]))
os.makedirs('/tmp/capsmoke', exist_ok=True)
only = sys.argv[1:] 
for name, m in groups:
    for i in range(0, len(m), 12):
        part = m[i:i+12]; tag = f'{name}{i//12+1}'
        if only and tag not in only and name not in only: continue
        out = subprocess.run(['tools/smoke-scene.sh', tag, ','.join(part)], capture_output=True, text=True, timeout=600)
        open(f'/tmp/capsmoke/{tag}.txt', 'w').write(out.stdout + out.stderr)
        print(tag, len(part), 'done', flush=True)
