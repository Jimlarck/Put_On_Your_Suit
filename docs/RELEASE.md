# Local release candidates

Run these commands from this source folder. They create local files and do not install or publish the mod.

```bash
DOTNET_CLI_HOME=/tmp/ostranauts-dotnet bash scripts/mod.sh build --game-dir /ostranauts
mkdir -p release/candidate
cd ..
zip -q -r put_on_your_suit/release/candidate/PutOnYourSuit-1.2.5-source.zip put_on_your_suit \
  -x 'put_on_your_suit/.git/' 'put_on_your_suit/.git/*' \
     'put_on_your_suit/release/' 'put_on_your_suit/release/*' \
     'put_on_your_suit/dist/' 'put_on_your_suit/dist/*' \
     'put_on_your_suit/**/bin/' 'put_on_your_suit/**/bin/*' \
     'put_on_your_suit/**/obj/' 'put_on_your_suit/**/obj/*' \
     'put_on_your_suit/**/__pycache__/' 'put_on_your_suit/**/__pycache__/*' \
     'put_on_your_suit/**/*.pyc'
cd put_on_your_suit
candidate_stage="$(mktemp -d /tmp/put-on-your-suit-release.XXXXXX)"
mkdir -p "$candidate_stage/Ostranauts_Data/Mods" "$candidate_stage/BepInEx/plugins"
cp -a mods/PutOnYourSuit "$candidate_stage/Ostranauts_Data/Mods/"
cp src/PutOnYourSuit/bin/Release/net472/PutOnYourSuit.dll "$candidate_stage/BepInEx/plugins/"
(cd "$candidate_stage" && zip -q -r "$OLDPWD/release/candidate/PutOnYourSuit-1.2.5-install.zip" Ostranauts_Data BepInEx)
```

Copy the install ZIP contents into the game directory. Keep the testing and Workshop profiles in `scripts/mod.sh` separate from these review archives.
