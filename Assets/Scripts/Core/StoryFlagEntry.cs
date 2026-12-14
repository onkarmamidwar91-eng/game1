using System;
using System.Collections.Generic;

namespace Kurukshetra.Core
{
    /// <summary>
    /// Serializable key-value entry for story flags because JsonUtility does not serialize Dictionary directly.
    /// </summary>
    [Serializable]
    public class StoryFlagEntry
    {
        public string key;
        public bool value;
    }
}
