using Godot;
using RandomForestGame.Scripts.Resources;
using System;

public partial class InventorySlot : Control
{
	[Export]
#nullable enable
	public Item? CurrentItem { get; set; } = null;

	[Export]
	public TextureRect Frame { get; set; }

	[Export]

	public RichTextLabel Counter { get; set; }
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		if (CurrentItem is not null) Frame.Texture = CurrentItem.Icon;
		else Counter.Visible = false;
		
	}

	public void UpdateCount(int changedAmount)
	{
		CurrentItem.Count += changedAmount;

		if(CurrentItem.Count <= 0)
		{
			Counter.Visible = false;
			CurrentItem = null;
			Frame.Texture = null;
			return;
		}

        Counter.Text = (CurrentItem.Count <= CurrentItem.MaxSize) ? CurrentItem.Count.ToString() : $"[color=red]{CurrentItem.Count.ToString()}[/color]";
    }

	public void ChangeCurrentItem(Item Change)
	{
		CurrentItem = Change;
		Frame.Texture = CurrentItem.Icon;
		Counter.Visible = true;
		Counter.Text = (CurrentItem.Count <= CurrentItem.MaxSize)? CurrentItem.Count.ToString() : $"[color=red]{CurrentItem.Count.ToString()}[/color]";
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
