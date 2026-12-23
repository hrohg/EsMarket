using System;

namespace ES.Common.Helpers
{
    /// <summary>
    /// One step of the loading window
    /// </summary>
    public class LoadingStep
    {
        /// <summary>Shown to the user while the step is running</summary>
        public string Name { get; private set; }
        /// <summary>Runs in a background thread. An exception means that the step failed and has to be repeated.</summary>
        public Action Action { get; private set; }
        /// <summary>The other running copies of the program must be closed first</summary>
        public bool IsExclusive { get; private set; }

        public LoadingStep(string name, Action action, bool isExclusive = false)
        {
            Name = name;
            Action = action;
            IsExclusive = isExclusive;
        }
    }
}
