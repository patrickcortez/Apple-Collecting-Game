using ExportTooltips;
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RandomForestGame.Scripts.Resources
{
    [GlobalClass]
    public partial class Item(string name,int max,ItemType type=ItemType.Consumable,Texture2D icon=null) : Resource
    {
        [Export(PropertyHint.InputName)]
        [ExportTooltip("Name of the [b]item[/b]")]
        public string Name { get; set; } = name;

        [Export(PropertyHint.Range,"0,64,1")]
        [ExportTooltip("Max count of the item")]
        public int MaxSize { get; set; } = max;

        [Export(PropertyHint.Range,"1,100,1,or_greater")]
        [ExportTooltip("Initial count of the item")]
        public int Count { get; set; } = 1;

        [Export(PropertyHint.Enum)]
        [ExportTooltip("What kind of type is the item")]
        public ItemType Type { get; set; } = type;

        [Export(PropertyHint.ResourceType,"Texture2D")]
        [ExportTooltip("Icon of the item. To be used in other controls")]
        public Texture2D Icon { get; set; } = icon;

        public Item() : this("",1) {  }
    }
}
