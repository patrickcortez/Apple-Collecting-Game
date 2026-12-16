using Godot;
using System;

public partial class PlayerNode : Node2D
{
	// Called when the node enters the scene tree for the first time.

	[Export]
	public GameManager gamemaster { get; set; }

	[Export]
	public InventorySlot[] Slots;

    private void ClearSlots()
    {
        foreach (var item in Slots) // Clear item count on all slots and set the item to null
        {
            item.CurrentItem.Count = 1;
            item.CurrentItem = null;
        }
    }

    public override void _Ready()
	{
		gamemaster.GameWin += () =>
		{
			ClearSlots();
		};
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
