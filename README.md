# Suikoden Save Decrypter

A tool to decrypt and encrypt saves for Suikoden I & II HD Remaster.

Make sure to backup your saves!

## Usage

- Decrypt a save file in a formatted json :
```
SuikodenSaveDecrypter decrypt --input Data1 --output Data1.json --prettify
```
- Encrypt a save file :
```
SuikodenSaveDecrypter encrypt --input Data1.json --output Data1
```

## Saves location

Saved are stored in `(GAME_PATH)\Save\(USER_ID)\gsd1\` for Suikoden 1 and `(GAME_PATH)\Save\(USER_ID)\gsd2\` for Suikoden 2.

The save names start with `Data` and end with the slot number, from 1 to 16 (e.g. `Data1`).

## License

Suikoden Save Decrypter is available on Github under the MIT license.
