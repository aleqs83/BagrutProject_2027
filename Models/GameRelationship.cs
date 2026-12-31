using System;
using System.Collections.Generic;
using System.Text;

namespace BagrutProject_2027.Models
{
    public class GameRelationship
    {
        // The ID of the original game.
        public int ParentGameId { get; set; }

        // The ID of the related game.
        public int RelatedGameId { get; set; }

        // port, remake, remaster or version.
        public string RelationshipType { get; set; } = "";

        // The actual game information.
        public Game? RelatedGame { get; set; }
    }
}
