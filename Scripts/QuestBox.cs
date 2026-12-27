using Godot;
using RandomForestGame.Scripts.QuestCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata.Ecma335;

public partial class QuestBox : Control
{
	// Called when the node enters the scene tree for the first time.

	[Export]
	public Label myLabel { get; set; }
	[Export]
	public VBoxContainer myVbox { get; set; }
	[Export]
	public Theme CheckBoxTheme { get; set; }

	private List<CheckBox> CheckBoxes;
	private int iter = 0;

	public void AddTask(string Text,string QuestTitle="",bool isHidden=false)
	{
		try
		{
			string CommonName = "CheckBox{iter}";

			GD.Print("CheckBox theme: ",(CheckBoxTheme is null)? true:false);

			if (QuestTitle.Length > 0) myLabel.Text = QuestTitle;

			CheckBox tmp = new()
			{

				Text = Text,
				CustomMinimumSize = new Vector2(122, 54),
				Name = CommonName,
				Theme = CheckBoxTheme,
				AutowrapMode=TextServer.AutowrapMode.WordSmart,
				ToggleMode=true,
				MouseFilter=MouseFilterEnum.Ignore,
				FocusMode=FocusModeEnum.None,
				Visible = (isHidden) ? false:true
				
			};


			CheckBox dup = CheckBoxes.FirstOrDefault(ck => ck.Text == Text,null);

			if (dup is not null) return; // duplicate guardrail

			myVbox.AddChild(tmp);

			iter++;
			CheckBoxes.Add(tmp);
		}catch(Exception ex)
		{
			GD.PrintErr(ex);
		}
	}

	public void Clear()
	{
		foreach(CheckBox box in CheckBoxes)
		{
			myVbox.RemoveChild(box);
		}

		myLabel.Text = "None";
		CheckBoxes.Clear();
	}

	public void ToggleTaskVisibility(string Title)
	{
		try
		{
			CheckBox box = CheckBoxes.FirstOrDefault(item => item.Text == Title);
			GD.Print("Box title: ",box.Text);
			box.Visible = true;
		}catch(Exception ex)
		{
			GD.PrintErr(ex);
		}
    }

	public void CheckOffTask(string Title)
	{
		CheckBox box = CheckBoxes.FirstOrDefault(item => item.Text == Title);
		box.ButtonPressed = true;
	}

	public override void _Ready()
	{
		CheckBoxes = new();

	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
