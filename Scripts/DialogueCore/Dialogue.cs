using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RandomForestGame.Scripts.DialogueCore
{
    public partial class Dialogue : Node
    {

        public string Name { get; set; }

        public DialogueNode[] Dialogues { get; set; }

    }
}
