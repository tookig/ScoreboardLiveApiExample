using System;
using System.Collections.Generic;
using System.Text;

namespace ScoreboardLiveApi {
  public class PointSpecial {
    public string Value { get; set; }
    private PointSpecial(string value) {
      Value = value;
    }

    public static PointSpecial None   { get { return new PointSpecial(""); } }
    public static PointSpecial Warning { get { return new PointSpecial("Warning"); } }
    public static PointSpecial Fault { get { return new PointSpecial("Fault"); } }
    public static PointSpecial Injury { get { return new PointSpecial("Injury"); } }
    public static PointSpecial Disqualification { get { return new PointSpecial("Disqualified"); } }
    public static PointSpecial Retired { get { return new PointSpecial("Retired"); } }
    public static PointSpecial Referee { get { return new PointSpecial("Referee"); } }
    public static PointSpecial FirstServer { get { return new PointSpecial("FirstServer"); } }
    public static PointSpecial FirstReceiver { get { return new PointSpecial("FirstReceiver"); } }

    public static PointSpecial FromString(string value) {
      return value switch {
        "Warning" => Warning,
        "Fault" => Fault,
        "Injury" => Injury,
        "Disqualified" => Disqualification,
        "Retired" => Retired,
        "Referee" => Referee,
        "FirstServer" => FirstServer,
        "FirstReceiver" => FirstReceiver,
        _ => None,
      };
    }

    public override string ToString() {
      return Value;
    }

    public override bool Equals(object? obj) {
      if (obj == null || GetType() != obj.GetType()) {
        return false;
      }
      PointSpecial s = (PointSpecial)obj;
      return Value == s.Value;
    }

    public override int GetHashCode() {
      return Value.GetHashCode();
    }

    public static bool operator ==(PointSpecial s1, PointSpecial s2) {
      return s1.Equals(s2);
    }

    public static bool operator !=(PointSpecial s1, PointSpecial s2) {
      return !s1.Equals(s2);
    }

    public static implicit operator string(PointSpecial s) {
      return s.Value;
    }

    public static implicit operator PointSpecial(string s) {
      return FromString(s);
    }
  }
}
