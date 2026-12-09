using Godot;
using RandomForestGame.Scripts;
using System;
using System.Text;

public partial class Shell : Control
{
	// Called when the node enters the scene tree for the first time.
	RichTextLabel OutputField;
	PanelContainer InputContainer, OutputContainer;

	LineEdit InputField;
	Commander command;
	[Export]
	PauseController pause;
	[Export]
	Node2D Gamemaster;
	public override void _Ready()
	{
		OutputContainer = GetNode<PanelContainer>("CanvasLayer/PanelContainer");
		InputContainer = GetNode<PanelContainer>("CanvasLayer/PanelContainer2");

		OutputContainer.Visible = false;
		InputContainer.Visible = false;

		InputField = GetNode<LineEdit>("CanvasLayer/PanelContainer2/Input");
		OutputField = GetNode<RichTextLabel>("CanvasLayer/PanelContainer/Output");
		command = new(OutputField,Gamemaster);

		InputField.TextSubmitted += (text) =>
		{
			command.ParseCommand(text);
			InputField.Clear();
		};
        ProcessMode = ProcessModeEnum.Always;

    }

	public void Write(string text, params object[] items)
	{
		command.Print(text,items);
	}

	public void WriteErr(string text,params object[] items)
	{
        command.PrintErr(text, items);
    }

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{

		if (Input.IsActionJustPressed("TerminalToggle"))
		{
            OutputContainer.Visible = !OutputContainer.Visible;
            InputContainer.Visible = !InputContainer.Visible;
        }

		

	}
}
