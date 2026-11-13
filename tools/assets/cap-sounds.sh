#!/bin/bash
# Copies the CAP sounds the port plays (sources/RafaelDeJongh_cap_resources/sound) to sbox/Assets/capsounds/<same relative path>,
# in the repo and in the Windows checkout (F:\gmod-sbox). Not committed (CAP is personal use only), see .gitignore.
set -e
cd "$(dirname "$0")/../.."
SRC=sources/RafaelDeJongh_cap_resources/sound
LIST="stargate/chevron.mp3 stargate/chevron2.mp3 stargate/chevron_dhd.mp3 stargate/dial_fail_sg1.mp3 alexalx/stargate/gate_roll_long.wav stargate/chevron_lock.mp3 stargate/chevron_incoming.mp3 stargate/dial_fail.mp3 stargate/gate_open.mp3 stargate/gate_close.mp3
stargate/gate_roll.mp3 stargate/travel.mp3 stargate/iris_open.mp3 stargate/iris_close.mp3 stargate/iris_hit.mp3 stargate/iris_atlantis_open.mp3 stargate/iris_atlantis_close.mp3 stargate/iris_atlantis_hit.mp3 stargate/iris_atlantis_loop.wav stargate/iris_open_atlantis.mp3 stargate/wormhole_loop.wav stargate/supergate/supergate.wav
stargate/teleport.mp3 stargate/teleport_2.mp3 stargate/teleport_3.mp3 stargate/teleport_4.mp3 stargate/teleport_5.mp3 stargate/teleport_6.mp3 stargate/teleport_7.mp3 stargate/teleport_8.mp3 stargate/sg1/lock.mp3 stargate/sg1/lock_2.mp3 stargate/sg1/lock_3.mp3 stargate/sgc_chevron.mp3 stargate/sgc_chevron2.mp3 stargate/universe/fail3.wav stargate/sg1/lock_dhd.mp3 stargate/sg1/fail.mp3
stargate/dhd/sg1/press.mp3 stargate/dhd/sg1/press_2.mp3 stargate/dhd/sg1/press_3.mp3 stargate/stargate/ring_usual_start.wav
tech/ring_transporter2.wav tech/ring_transporter3.wav tech/ring_transporter.mp3 tech/asgard_teleport.mp3 tech/atlantis_transport.wav
button/ring_button1.mp3 button/ring_button2.mp3
weapons/drone_shot.mp3 weapons/drone_flyby.mp3 weapons/railgun_shoot.wav weapons/dest_single.wav weapons/dest_main_cannon.wav weapons/tollana_fire.wav
weapons/hatak_fire.mp3 weapons/tac_shoot.wav weapons/ori_beam.wav weapons/asuran_beam.wav weapons/aschen_fire.wav weapons/hd_shot1.mp3 weapons/hd_shot2.mp3
weapons/wraith_stunner.wav weapons/minidrone_turnon.wav
stargate/dhd/sg1/press_4.mp3 stargate/dhd/sg1/press_5.mp3 stargate/dhd/sg1/press_6.mp3 stargate/dhd/sg1/press_7.mp3 stargate/dhd_sg1.mp3 stargate/dhd_atlantis.mp3
stargate/universe/chevron.mp3 stargate/chevron_lock_atlantis_incoming.mp3 stargate/stargate/dhd/dhd_usual_dial.wav
stargate/chevron/chev_usual_1.wav stargate/chevron/chev_usual_2.wav stargate/chevron/chev_usual_3.wav stargate/chevron/chev_usual_4.wav stargate/chevron/chev_usual_5.wav stargate/chevron/chev_usual_6.wav stargate/chevron/chev_usual_7.wav
shields/shield_hit.mp3 shields/shield_engage.mp3 shields/shield_disengage.mp3"
for dest in sbox/Assets/capsounds /mnt/f/gmod-sbox/sbox/Assets/capsounds; do
  [ -d "$(dirname "$dest")" ] || continue
  for f in $LIST; do [ -f "$SRC/$f" ] && install -D -m 644 "$SRC/$f" "$dest/$f" || echo "missing $f"; done
done
ls -R sbox/Assets/capsounds | wc -l
