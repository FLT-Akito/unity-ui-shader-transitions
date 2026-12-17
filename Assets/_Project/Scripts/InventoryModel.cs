using R3;

public class InventoryModel
{
    readonly ReactiveProperty<bool> hasItem = new(true);
    public ReadOnlyReactiveProperty<bool> HasItem => hasItem;

    // アイテムを捨てる
    public void Discard()
    {
        hasItem.Value = false;
    }

    // アイテムを元に戻す
    public void Restock()
    {
        hasItem.Value = true;
    }
}
