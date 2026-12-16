using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RandomForestGame.Scripts.QuestCore
{
    public partial class  Quest : Resource
    {
        public string Name { get; set; }

        public Task[] Tasks { get; set; }

        public bool Finished { get; set; } = false;
    }
}
