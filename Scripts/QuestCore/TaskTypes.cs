using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RandomForestGame.Scripts.QuestCore
{
    public enum TaskType
    {
        Item=0, // Item retrieval/Collection
        NPC=1, // Talking to NPCs
        Location=2, // visiting locations
        Enemy=3, // Future use, For killing Enemies. Maybe i wont even implement combat
        Dual = 4, // Task w/ dual purpose item retrieval, talk to npc or go to location
        Placement = 5, // place an item at a location
        Bug=5 // literal video game bugs
    }
}
