# 0007: Pack desserts borrow a game dessert's form and outlive their pack

Date: 2026-12-21. Status: accepted on 2026-12-21, implemented on 2026-12-22.

## Context

The first request from players was something to serve to customers. New drinks are out for now: drinks are a fixed list of 13 values wired into the coffee machine, the guests' orders and the price list (419 references in 38 files of game 0.4.5), and the game's author touches those files with every drink he adds. Desserts are different: each one is a record with a text id, and the game already accepts desserts the player designs.

A spike (local branch `spike/pack-desserts`) put one dessert into the game with a test plugin. These facts come from it and from reading the game:

- Every reader goes through `DessertCatalog`, and one private getter, `Kinds`, feeds all its public members. Patched there, a new dessert showed up in Arti's order window, was accepted by the display case and was on the list guests pick from.
- A dessert needs an icon, a plate picture for each bite and, when eaten by hand, a held picture for each bite: six pictures for a two-bite cookie.
- All desserts share one item type. A piece is the item id `dessert_<kind>@<batch>`, and saves keep kind ids as text in formats that use punctuation as separators.
- When a kind is unknown, the inventory drops its pieces on load, but the display case keeps them and still offers them to guests, who then ask for something nobody can serve.
- The game itself keeps two sorts of dessert usable without listing them: festive ones out of season and recipes the player deleted. `DessertCatalog.TryGet` resolves them after the lookup in the list fails.

## Decision

**Format.** A new content section, `desserts`, read like `items`:

```json
{
  "desserts": [
    {
      "id": "honey_cake",
      "name": "Honey Cake Slice",
      "form": "carrot_cake",
      "icon": "assets/honey_cake.png",
      "level": 1,
      "price": 30,
      "energy": 55,
      "perk": { "kind": "tips", "percent": 10 }
    }
  ]
}
```

- `form` is required: the id of one of the game's 16 regular desserts. The pack dessert takes its way of eating, its number of bites and its plate and held pictures from the form. The icon is the pack's own, so a dessert costs one picture.
- `level` (1 to 8, 1 when absent) is the partnership level with Arti that unlocks it. `price` (1 to 1000) is the catalog price; the game derives Arti's price and the standard selling price from it. `energy` (1 to 500) is what the player gets from eating it.
- `perk` is optional: `speed`, `lowerDrain`, `gatherLuck`, `tips` or `reputation`, with a percentage from 1 to 50. The game's own desserts stay between 5 and 15, and the game clamps what a perk can do, so the limit is about balance and typos.
- Items and desserts of a pack share one id space: an id cannot be both.
- The name is translated through the pack's `i18n` files, like any other text.
- There is no recipe field: the oven uses the game's standard recipe for desserts it has no entry for.
- Packs that use the section need `"framework": "^0.1.4"`.

**Kind id.** `ccf_<8 hex digits>_<local id>`, where the digits are the 32-bit FNV-1a hash of `<pack id>/<local id>`. It has only lowercase letters, digits and underscores, so it is safe in every save format, and the local id keeps logs readable. Two desserts that land on the same kind id are a load error for the second one.

**Adapters.**

- Catalog: a postfix on `DessertCatalog.Kinds` appends the pack desserts after the game's, with one extended array cached for each array the game returns. A postfix on `DessertCatalog.TryGet` resolves orphans.
- Art: a prefix on `DessertItems.IconOf` returns the pack icon; a prefix on `DessertPictures.Held` and `Plate` replaces the kind with its form.
- If the catalog patch cannot be applied, desserts are off as a whole and the report says so. Items keep working.

**Orphans.** A dessert whose pack was removed stays usable until its pieces are gone.

- At every commit the ledger records what is needed to keep each installed pack dessert working: kind id, pack id, name, form, level, price, energy and perk.
- The records are a `desserts` list in the save guard file. The format number stays 1: the list is an addition, and a file without desserts is written exactly as before.
- Ledger entries whose pack is missing are orphans. They resolve through `TryGet` but are not in `Kinds`: Arti does not bake them, the oven and the price list do not show them, and the pieces already in the bag, the display case, the fridge and the boxes can still be shown, ordered by guests, served, eaten and sold, and they spoil as usual.
- The ledger is read when the game asks for a `ccf_` id it does not know, whatever asks first, so no storage can load before the orphans are known. A save that was never loaded (a new game) has no active ledger yet; its records are written at its first commit.
- An orphan shows the icon of its form and the name as the pack wrote it, because the pack's picture and translations are gone.
- A `ccf_` id with no record (the ledger is missing or damaged) still resolves, as the game does for a player's recipe that is gone: a plain dessert with the first form, its price and energy, no perk, and a name made from the local id. A record that cannot be read is skipped on its own and never costs the parked items in the same file. A record whose form is gone from the game falls back to the first form.
- When the pack comes back, its own definition replaces the ledger entry. Entries are never removed on their own; each is a few dozen bytes. Starting a new game in a slot removes the file with the rest of the save.

**Known forms.** Core carries the list of the 16 regular dessert ids with their way of eating and bites, so `ccf validate` rejects a wrong `form` and suggests the closest one. The plugin checks again against the real catalog.

**Hot reload.** Desserts are read when the game starts. The reloader reports that a change to them needs a restart.

## Alternatives

- New drinks: by a rough count, fifteen patches in the files that change most, plus a new control on the coffee machine.
- Parking the pieces in the ledger, as the save guard does with items: every dessert storage (bag, display case, fridge, boxes, waiter) would need its own guard, each with batches and freshness to keep.
- Pack pictures for every bite: precise, but six or more pictures for each dessert. It can come later as optional fields.
- A kind id spelled from the pack id with dots turned into underscores: readable, but two packs can collide.
- A recipe field now: it needs ingredient groups by item type, pack items included. Later.

## Consequences

- An author adds a dessert with one picture and a few lines of JSON.
- Removing a pack loses no dessert and leaves nothing a guest can ask for and not get.
- On the plate and in the hands, a pack dessert looks like its form. Only the icon is its own.
- Removing the framework itself still drops the pieces in the bag, and pieces in the display case stay there, unservable, until they spoil. This joins the known limits.
- `Kinds` is private. A game update that renames it turns desserts off, with a line in the report, and does not affect items.
- An orphan's name is no longer translated.
- Verified in the game on 2026-12-22 (game 0.4.5, a test pack with two desserts): catalog, level lock, translated names, pack icon, borrowed pictures, display case, bag, Arti's window, the records in the ledger, orphans with the pack removed (bag and case kept, form icon, gone from Arti's window), the pack coming back, a new game covered from its first commit, the hot reload notice.
- Verified with a live guest on 2026-12-22 (same game and test pack, the cafe opened by the dev harness): a seated guest wished for the pack dessert, was served a piece from the display case and paid the pack's price; the sale went into the game's tally under the dessert's name in saves; the plate showed the form's pictures through its four bites and was cleared. No errors in the log.
- Verified the same afternoon, with the pack installed and again with it removed: the dessert fridge, a chest, the big shelf, Arti's boxes (alone and next to a game dessert), a pending order, a finished batch in the oven, the player's price, the menu switch, the active perk and a recipe designed by the player. With the pack installed: the spoiled picture, the Halloween and New Year catalogs, a drink and a dessert ordered together at the counter, and the waiter taking pieces from the display case to the tables. With the ledger deleted and with a damaged record: every piece usable, parked items kept.
- Verified with the pack removed as well: a guest's combined order, the waiter, and a record whose form the game does not have (the name was changed by hand in the file).
- Not verified yet: Arti walking in with a delivery that holds a pack dessert (the delivery itself was run without him), and a real game update that removes a form.
