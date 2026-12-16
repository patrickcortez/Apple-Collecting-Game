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

        public string Color { get; set; }
        public DialogueNode[] Dialogues { get; set; }

        public bool hasNextNode { get; set; } = false;

        public string NextNode { get; set; } = "NaN";


    }
}
