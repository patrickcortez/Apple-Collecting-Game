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
            GetTree().Paused = shouldpause;
            EmitSignal(SignalName.Paused);
        }

        public override void _Ready()
        {

            ProcessMode = ProcessModeEnum.Always;

        }

        public override void _Process(double delta)
        {
            
        }
    }
}
