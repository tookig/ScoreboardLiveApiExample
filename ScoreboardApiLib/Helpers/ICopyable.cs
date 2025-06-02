using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScoreboardLiveApi.Helpers {
  public interface ICopyable<T> {
    T DeepCopy();
  }
}
