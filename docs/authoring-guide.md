# Authoring guide

Everything a content pack can contain in format 1. New here? [Your first pack](first-pack.md) gets an item into Kate's shop in a few minutes, and `ccf new-pack yourname.packname` writes a working pack to start from.

## Where packs live

Any folder under `BepInEx/plugins` (up to five levels deep) that contains a `ccf-pack.json` is a pack. Mod managers can install packs next to their own folders.

## Manifest: `ccf-pack.json`

| Field | Required | Meaning |
|---|---|---|
| `format` | yes | Always `1` for now. |
| `id` | yes | Unique id in the form `author.mod`, lowercase, digits, `_` or `-`, dot-separated, 3 to 64 characters. **Never change it after release**: saves store items by this id. |
| `name` | yes | Shown in the report. |
| `version` | yes | Semantic version, e.g. `1.2.0`. |
| `author` | yes | |
| `description` | no | |
| `framework` | no | Framework versions the pack works with, e.g. `^0.1.0`. Packs for a newer framework are refused with a clear message. |
| `dependencies` | no | List of `{ "id": "...", "version": "...", "optional": false }`. |
| `content` | no | Content files to read, relative to the pack. Without it, every `.json` under `content/` is read in name order. |
| `languages` | no | New languages: `{ "code": "pl", "name": "Polski" }`. |

### Version ranges

| Range | Accepts |
|---|---|
| `*` or empty | anything |
| `1.2.0` | 1.2.0 or newer |
| `>=1.2.0 <2.0.0` | both conditions (space means AND) |
| `^1.2.0` | 1.2.0 up to, not including, 2.0.0 (for 0.x: up to the next minor) |
| `~1.2.0` | 1.2.0 up to, not including, 1.3.0 |
| `=1.2.0` | exactly 1.2.0 |

A bare version means "this or newer", unlike npm.

### Load order

Dependencies load before the packs that need them; ties go by id. A pack whose required dependency is missing, too old, or failed to load is not loaded, and neither are packs that need it. Cycles are refused. An optional dependency only affects the order.

## Content files

A content file is an object whose keys are content types. Format 1 knows `items`.

```json
{ "items": [ { ... }, { ... } ] }
```

JSON here may contain `//` and `/* */` comments and trailing commas.

### Items

| Field | Required | Default | Limits |
|---|---|---|---|
| `id` | yes | | lowercase letters, digits, `_`; up to 48 characters; unique in the pack |
| `name` | yes | | up to 64 characters |
| `description` | no | empty | up to 400 characters |
| `icon` | yes | | PNG or JPG path inside the pack |
| `maxStack` | no | 99 | 1 to 999 |
| `category` | no | `resources` | `resources`, `seeds`, `coffeeProducts`, `decor` |
| `food` | no | | see below |
| `shop` | no | | see below |

The game sees the item as `ccf:<pack id>/<item id>`, e.g. `ccf:tiagolauer.cozysnacks/matcha_cookie`.

Icons are drawn pixel-perfect (no smoothing) at the same scale as the game's own item icons.

#### `food`

| Field | Required | Limits |
|---|---|---|
| `energy` | yes | 1 to 500 |
| `heldIcon` | no | picture shown in the player's hands while eating; the icon is used without it |

Food is eaten from the hotbar with E, like the market snacks. Mention it in the description; the game's own foods do.

#### `shop`

Lists the item on Kate's shelf. It restocks every day. A category shows only when the game has opened it for the player: early in a new game, `baking` is still closed, so its items are listed but out of sight. `other` is always visible.

`newYear` (from 0.1.2) puts the item on Kate's New Year tab, next to the trees and garlands. The game opens that tab on day 22 of winter, in the game's own calendar, and keeps it open until winter ends. Outside those days the item is still listed but nobody sees it, so keep anything players need all year in another category. A pack that uses `newYear` needs `"framework": "^0.1.2"`.

| Field | Required | Default | Limits |
|---|---|---|---|
| `price` | yes | | 1 to 100000 |
| `dailyStock` | no | 10 | 1 to 999 |
| `lotSize` | no | 1 | units per purchase, 1 to 99 |
| `category` | no | `other` | `coffee`, `tea`, `pets`, `seeds`, `other`, `baking`, `newYear` |

## Translations

`i18n/<language code>.json`, one file per language, maps the English text to the translation:

```json
{ "Matcha Cookie": "Biscoito de Matcha" }
```

This is how the game itself translates, so a pack can also translate or fix any of the game's texts. When two packs translate the same text differently, the one that loads later wins and the report warns.

An `en.json` changes English texts.

The game ships `en`, `ru`, `fr`, `de`, `es` and `pt`. Declare any other language in the manifest's `languages` and add its file: it shows in the game's language list, and texts without a translation stay in English. Languages that need other alphabets (Chinese, Japanese, Korean) also need a font the game does not have yet; that is planned, not done.

## Uninstalling and the save guard

When a save is loaded, items from packs that are not installed are moved to `slotN.sav.ccf.json` next to the save instead of being lost. When the pack comes back, they return to the inventory. The game's own items are never touched.

Covered in 0.1.0: the inventory and the basket.

From 0.1.1, also chests (including their labels), the big shelf and the waiter's storage. Items there stay in their slot while the pack is missing and show up in the same place when it returns. If the player fills that slot in the meantime, the item returns to the inventory instead. The food and dessert fridges only take the game's own ingredients and desserts, so pack items never end up there.

Removing the framework itself is different: nothing guards the save then, and the game drops pack items on its next save.

## Error codes

| Code | Meaning |
|---|---|
| CCF001 | The JSON cannot be read; the message gives line and column. |
| CCF002 | A file cannot be opened. |
| CCF011 | The manifest needs a newer framework format. |
| CCF013 | The same pack is installed twice. |
| CCF014 | The pack needs another framework version. |
| CCF020 | A required dependency is missing. |
| CCF021 | A dependency has the wrong version. |
| CCF022 | Dependencies form a cycle. |
| CCF023 | A dependency failed to load. |
| CCF024 | An optional dependency has the wrong version and is ignored. |
| CCF030 | Unknown field (often a typo; the message suggests the right name). |
| CCF031 | Invalid value. |
| CCF032 | Required field missing. |
| CCF033 | Wrong type, e.g. text where a number is expected. |
| CCF034 | Unknown content type. |
| CCF035 | The same id is used twice. |
| CCF036 | A referenced file does not exist. |
| CCF037 | A path points outside the pack. |
| CCF040 | A translation file name is not a language code. |
| CCF042 | Two packs translate the same text differently. |
| CCF043 | Two packs add the same language with different names. |
| CCF050 | Pack loaded (summary). |
| CCF051 | No packs found. |

A broken item is skipped on its own; the rest of the pack still loads.
