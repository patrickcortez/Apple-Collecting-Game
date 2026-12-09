using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace RandomForestGame.Scripts
{
    [GlobalClass]
    public partial class PauseController : Node
    {
        [Signal]
        public delegate void PausedEventHandler();
        [Export]
        public Control PauseUI { get; set; }

        public override void _UnhandledInput(InputEvent @event)
        {
            if (@event.IsActionPressed("PauseToggle"))
            {
                TogglePause();
                GetViewport().SetInputAsHandled();
            }
        }

        public void TogglePause()
        {
            SetPause(!GetTree().Paused);
        }

        public void SetPause(bool shouldpause)
        {
            PauseUI.Visible = !PauseUI.Visible;
            GetTree().Paused = shouldpause;
            EmitSignal(SignalName.Paused);
        }

        public override void _Ready()
        {

            ProcessMode = ProcessModeEnum.Always;
            PauseUI.Visible = false;

        }

        public override void _Process(double delta)
        {
            
        }
    }
}
