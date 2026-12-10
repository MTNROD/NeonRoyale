namespace NeonRoyale.Combat
{
    public readonly struct InventoryItemStack
    {
        public InventoryItemStack(ItemDefinition item, int count)
            : this(item, count, count)
        {
        }

        public InventoryItemStack(ItemDefinition item, int count, int stackLimit)
        {
            Item = item;
            Count = count;
            StackLimit = stackLimit;
        }

        public ItemDefinition Item { get; }
        public int Count { get; }
        public int StackLimit { get; }
    }
}
