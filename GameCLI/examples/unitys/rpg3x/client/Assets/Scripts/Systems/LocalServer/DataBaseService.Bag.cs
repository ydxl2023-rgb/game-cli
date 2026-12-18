using System.Linq;
using Config;
using Oathx.Sql;

/// <summary>Shared inventory in the same transaction as the selected hero.</summary>
public sealed partial class DataBaseService
{
    /// <summary>Preserve existing items and all child rows. A null owner denotes bag storage.</summary>
    private static void CreateBagSchema(ISqlSession session)
    {
        var children = new[] { "item_attributes", "item_sockets", "item_skills", "item_extensions" };
        foreach (var table in children)
            session.Execute("ALTER TABLE " + table + " RENAME TO previous_" + table);

        session.Execute("ALTER TABLE hero_items RENAME TO previous_items");
        session.Execute("CREATE TABLE hero_items(guid TEXT PRIMARY KEY,"
            + "hero_id INTEGER REFERENCES server_hero(id),part INTEGER NOT NULL,"
            + "config INTEGER NOT NULL,number INTEGER NOT NULL,level INTEGER NOT NULL,quality INTEGER NOT NULL,"
            + "apparel INTEGER NOT NULL,reward_id INTEGER,reward_number INTEGER,UNIQUE(hero_id,part))");
        CreateItemTables(session);
        session.Execute("INSERT INTO hero_items SELECT * FROM previous_items");
        foreach (var table in children)
        {
            session.Execute("INSERT INTO " + table + " SELECT * FROM previous_" + table);
            session.Execute("DROP TABLE previous_" + table);
        }

        session.Execute("DROP TABLE previous_items");
    }

    /// <summary>Loose instances use part zero. Positive parts are installed packs.</summary>
    private static BagData ReadBag(ISqlSession session)
    {
        var bag = new BagData();
        foreach (var row in session.Query("SELECT * FROM hero_items WHERE hero_id IS NULL ORDER BY part,rowid"))
        {
            var list = Int(row, "part") == 0 ? bag.items : bag.packs;
            list.Add(ReadItem(session, row));
        }

        return bag;
    }

    /// <summary>Check all instance identities before mutating the inventory.</summary>
    public BagResponse ChangeBag(ReqChangeBag request)
    {
        return database.Transaction(session =>
        {
            var revision = (long)session.Scalar("SELECT revision FROM master_player WHERE pid=1");
            var rows = session.Query("SELECT * FROM server_hero WHERE id=? AND unlocked=1", request.heroId);
            if (revision != request.revision || rows.Count == 0 || request.items == null)
                return null;

            var hero = ReadHero(session, rows[0]);
            var bag = ReadBag(session);
            if (!ApplyInventory(session, request, hero, bag))
                return null;

            session.Execute("UPDATE master_player SET revision=revision+1 WHERE pid=1");
            var response = new BagResponse
            {
                equipmentChanged = request.action == BagAction.Wear || request.action == BagAction.WearBest
                    || request.action == BagAction.Remove,
                revision = revision + 1,
                hero = ReadHero(session, rows[0]),
                bag = ReadBag(session)
            };

            foreach (var row in session.Query("SELECT * FROM master_resources"))
                response.resources.Add(Int(row, "prop_id"), row.GetInt64("number"));

            return response;
        });
    }

    /// <summary>Apply one validated move or a whole batch in the caller transaction.</summary>
    private static bool ApplyInventory(ISqlSession session, ReqChangeBag request, HeroData hero, BagData bag)
    {
        if (request.action == BagAction.WearBest)
        {
            var upgrades = EquipmentSystem.Recommend(hero, bag).ToArray();
            foreach (var upgrade in upgrades)
                Equip(session, hero, upgrade);

            return upgrades.Length > 0;
        }

        if (request.action == BagAction.Remove)
        {
            int capacity = BagEntity.baseCapacity + bag.packs.Sum(pack => Excel.itemConfig[pack.propId].Value);
            if (request.items.Length != 1 || bag.items.Count >= capacity)
                return false;

            var worn = hero.equipment.Values.FirstOrDefault(item => item.guid == request.items[0]);
            if (worn == null || EquipmentSystem.IsDefault(hero, worn))
                return false;

            ReturnItem(session, worn);

            return true;
        }

        var selected = bag.items.Where(item => request.items.Contains(item.guid)).ToArray();
        if (selected.Length == 0 || selected.Length != request.items.Length)
            return false;

        if (request.action == BagAction.Resolve)
        {
            if (selected.Any(item => item.resolvePrice == null || Excel.itemConfig[item.propId].PartType == 0))
                return false;

            foreach (var item in selected)
            {
                DeleteItem(session, item.guid);
                AddResource(session, item.resolvePrice.resourceId, item.resolvePrice.number);
            }

            return true;
        }

        if (selected.Length != 1)
            return false;

        var target = selected[0];
        if (request.action == BagAction.Wear && EquipmentSystem.CanWear(hero, target))
        {
            Equip(session, hero, target);

            return true;
        }

        var config = Excel.itemConfig[target.propId];
        if (request.action != BagAction.Expand || config.Type != 2 || config.Value <= 0
            || bag.packs.Count >= BagEntity.packSlots)
            return false;

        session.Execute("UPDATE hero_items SET part=? WHERE guid=?", bag.packs.Count + 1, target.guid);

        return true;
    }

    /// <summary>Swap by instance. Base costume parts are supplied by the character definition.</summary>
    private static void Equip(ISqlSession session, HeroData hero, ItemData item)
    {
        int part = Excel.itemConfig[item.propId].PartType;
        if (hero.equipment.TryGetValue(part, out var worn))
        {
            if (EquipmentSystem.IsDefault(hero, worn))
                DeleteItem(session, worn.guid);
            else
                ReturnItem(session, worn);
        }

        session.Execute("UPDATE hero_items SET hero_id=?,part=?,apparel=1 WHERE guid=?",
            hero.heroId, part, item.guid);
    }

    /// <summary>Move the same item and retain every rolled attribute.</summary>
    private static void ReturnItem(ISqlSession session, ItemData item)
    {
        session.Execute("UPDATE hero_items SET hero_id=NULL,part=0,apparel=0 WHERE guid=?", item.guid);
    }

    /// <summary>Remove one consumed instance with its ordered children.</summary>
    private static void DeleteItem(ISqlSession session, string guid)
    {
        session.Execute("DELETE FROM item_attributes WHERE guid=?", guid);
        session.Execute("DELETE FROM item_sockets WHERE guid=?", guid);
        session.Execute("DELETE FROM item_skills WHERE guid=?", guid);
        session.Execute("DELETE FROM item_extensions WHERE guid=?", guid);
        session.Execute("DELETE FROM hero_items WHERE guid=?", guid);
    }
}
