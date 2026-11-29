using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Serialization;

namespace ScoreboardLiveApi {
  public class Point : Helpers.ICopyable<Point> {
    [JsonPropertyName("point"), JsonConverter(typeof(Converters.IntToString))]
    public int Score { get; set; }

    [JsonPropertyName("player"), JsonConverter(typeof(Converters.IntToString))]
    public int PlayerIndex { get; set; }

    [JsonPropertyName("special")]
    public string? SpecialString { get; set; } = string.Empty;

    [JsonPropertyName("referee")]
    public bool Referee { get; set; }

    [JsonPropertyName("time")]
    public string? TimeString { get; set; }

    [JsonIgnore]
    public PointSpecial Special {
      get {
        return PointSpecial.FromString(SpecialString ?? string.Empty);
      }
      set {
        SpecialString = value.ToString();
      }
    }

    [JsonIgnore]
    public DateTime? Time {
      get {
        if (string.IsNullOrEmpty(TimeString)) return null;
        return DateTime.TryParse(TimeString, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime result) ? result : null;
      }
      set {
        TimeString = value?.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) ?? string.Empty;
      }
    }

    public override string ToString() {
      return String.Format("Score: {0}, PlayerIndex: {1}, Special: {2}, Referee: {3}", Score, PlayerIndex, SpecialString, Referee);
    }

    public Point DeepCopy() {
      return new Point() {
        Score = Score,
        PlayerIndex = PlayerIndex,
        SpecialString = SpecialString,
        Referee = Referee,
        TimeString = TimeString
      };
    }
  }
}
