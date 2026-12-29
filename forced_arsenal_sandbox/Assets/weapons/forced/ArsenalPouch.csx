// One loose item per kind, independent of the number of weapons.
public sealed class ArsenalPouch : Component
{
    public static ArsenalPouch CreateFor(Player player)
    {
        var obj=new GameObject(true,"Arsenal inventory");
        obj.Parent=player.GameObject;
        obj.LocalPosition=Vector3.Zero;
        var pouch=obj.Components.Create<ArsenalPouch>();
        obj.NetworkSpawn();
        return pouch;
    }
    [Sync(SyncFlags.FromHost)] public int Loose { get; set; }
}

public sealed class ArsenalPickup : BasePickup
{
    [Property] public int Slot { get; set; }

    public override bool CanPickup(Player player, PlayerInventory inventory)
    {
        if(!player.IsValid() || !inventory.IsValid() || (Slot!=1 && Slot!=2)) return false;
        var bag=player.GetComponentInChildren<ArsenalPouch>();
        return !bag.IsValid() || (bag.Loose & Slot)==0;
    }

    protected override bool OnPickup(Player player,PlayerInventory inventory)
    {
        if(!Networking.IsHost || !CanPickup(player,inventory)) return false;
        var bag=player.GetComponentInChildren<ArsenalPouch>();
        if(!bag.IsValid()) bag=ArsenalPouch.CreateFor(player);
        bag.Loose=bag.Loose | Slot;
        return true;
    }
}
