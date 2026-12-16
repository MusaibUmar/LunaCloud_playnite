using System.Collections.Generic;

namespace LunaCloud
{
    // Shapes of the Luna API responses (snake_case to match the JSON).
    public class ApiResponse
    {
        public string region { get; set; }
        public string last_updated { get; set; }
        public int count { get; set; }
        public List<ApiGame> games { get; set; }
        public string delta_from { get; set; } // set on a ?since= reply: games holds only changed ones
        public List<string> ids { get; set; }  // with delta_from: every game id, in order
    }

    public class ApiGame
    {
        public string id { get; set; }
        public string slug { get; set; }
        public string name { get; set; }
        public string category { get; set; } // standard | premium | claims
        public string url { get; set; }
        public string description { get; set; }
        public List<string> genres { get; set; }
        public List<string> developers { get; set; }
        public List<string> publishers { get; set; }
        public string release_date { get; set; } // yyyy-MM-dd
        public int? release_year { get; set; }
        public int? metacritic_score { get; set; }
        public AgeRating age_rating { get; set; }
        public List<string> inputs { get; set; }
        public List<string> game_modes { get; set; }
        public List<string> languages { get; set; }
        public List<string> video_quality { get; set; }
        public bool? gamenight { get; set; }
        public int? top_new_rank { get; set; }
        public int? recently_added_rank { get; set; }
        public string added_at { get; set; } // when the API first saw it (null = there before tracking began)
        public string status { get; set; }   // "new" until the next weekly scrape, then "active"
        public bool? editors_pick { get; set; }
        public bool? featured { get; set; }
        public Images images { get; set; }
        public string trailer_url { get; set; }
        public string claim_start { get; set; }
        public string claim_end { get; set; }
        public string claim_store { get; set; } // amazon | epic | gog | legacy | ubisoft | ea | steam | battlenet | null
        public Ratings ratings { get; set; }    // claims only; null when nothing matched
    }

    // Review scores the API adds to claims: Steam players' reviews and IGDB's critic score.
    // (The API also sends a Metacritic part; it isn't read, to keep two scores like the calendar.)
    public class Ratings
    {
        public SteamRating steam { get; set; }
        public IgdbRating igdb { get; set; }
    }

    public class SteamRating
    {
        public string url { get; set; }
        public string label { get; set; }  // Steam's own wording, e.g. "Very Positive"
        public int? percent { get; set; }  // may be missing (then label + count only)
        public int? count { get; set; }
    }

    public class IgdbRating
    {
        public string url { get; set; }
        public int? score { get; set; }    // 0-100
    }

    public class AgeRating
    {
        public string system { get; set; }
        public string id { get; set; }
        public string text { get; set; }
        public List<string> descriptors { get; set; }
    }

    public class Images
    {
        public string portrait { get; set; }
        public string landscape { get; set; }
        public string icon { get; set; }
        public string background { get; set; }
    }
}
