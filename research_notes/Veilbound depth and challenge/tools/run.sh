#!/bin/bash
S=C:/Users/nsarh/AppData/Local/Temp/claude/s/725961786906/scratchpad
G="C:/Users/nsarh/Downloads/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe"
n=$1; shift
mkdir -p $S/gap3/VeilboundTest_$n; cd $S/gap3/proj
env APPDATA="C:\\Users\\nsarh\\AppData\\Local\\Temp\\claude\\s\\725961786906\\scratchpad\\gap3\\VeilboundTest_$n" VEILBOUND_API_URL=http://127.0.0.1:1 FIGHT_JUDGE=0 "$@" \
timeout 1500 "$G" --headless --path . --fixed-fps 60 --audio-driver Dummy -s $S/gap3/whole.gd > $S/gap3/$n.log 2>&1
echo "$n exit $? $(date +%T)" >> $S/gap3/progress.txt
