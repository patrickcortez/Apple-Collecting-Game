using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RandomForestGame.Scripts.DialogueCore
{
    public class DialogueNode
    {
        public string Name { get; set; }

        public string[] Lines { get; set; }
        public string[] Responses { get; set; }
    }
}
