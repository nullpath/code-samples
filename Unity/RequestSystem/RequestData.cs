using System;

namespace CoreUtility {
    public struct Events {
        internal const float DefaultTime = 10f;
        
        // One of 2 condition is required
        internal Func<float> CallbacksTime;
        internal Func<bool> Until;
        
        internal Callback End;
        internal Callback Complete;
        
        internal Tick Tick;
        internal Tick TickFixed;

        internal bool ContainEvent() => End != null || Complete != null || Tick != null || TickFixed != null;
    }
    
    public static class EventsExtensions{
        public static Events? CheckSelf(this Events events) {
            if (events.ContainEvent())
                return events;

            return null;
        } 
    }

    public struct RequestData {
        internal const float DefaultTime = 10f;
        
        internal Callback Success;
        internal Callback Failed;
        internal Callback Interrupt;

        internal Events Events; 
        
        internal Func<bool> EntryCondition;
        internal Func<float> RequestingTime;
    }
    
    public delegate void Callback();
    public delegate void Tick(float progress);
}