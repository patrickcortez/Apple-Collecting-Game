using Godot;
using System;

public partial class MainMenu : Control
{
	// Called when the node enters the scene tree for the first time.
	private Button StartButton;
	private Button ExitButton;
	private Button HelpButton;
	[Export]
	public HelpMenu help { get; set; }

	[Export]
	public PackedScene mainGame;
	public override void _Ready()
	{
		StartButton = GetNode<Button>("CanvasLayer/StartButton");
		ExitButton = GetNode<Button>("CanvasLayer/ExitButton");
		HelpButton = GetNode<Button>("CanvasLayer/HelpButton");
		
		
        StartButton.Pressed += () => {

			Error result = GetTree().ChangeSceneToPacked(mainGame);

			GD.PrintErr(result);

        };

		HelpButton.Pressed += () =>
		{
			help.Visible = true;
		};

		ExitButton.Pressed += ()=>{
			GetTree().Root.PropagateNotification((int)NotificationWMCloseRequest);
			GetTree().Quit();
		};
    }

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{

	}
}
