using System;
using System.Collections.Generic;
using UnityEngine.Assertions;
using UnityEngine;

namespace CoreUtility {
    public class RequestSystem {
        readonly Queue<RequestData> _queue = new();
        
        Events? _event;
        RequestData? _request;

        float _time = 0;
        float _eventTime = 0;
        
        public event Action OnEmptyTick;
        public event Action OnEmptyFixedTick;
        
        public void Tick() {
            switch (_request.HasValue) {
                case false when _queue.Count > 0: FillRequest(); break;
                case true: {
                    TickRequests(); 
                    _time += Time.deltaTime;
                } break;
            }
            
            switch (_event.HasValue) {
                case true: {
                    TickEvent(); 
                    _eventTime += Time.deltaTime;
                } break;
                case false: OnEmptyTick?.Invoke(); break;
            }
        }
        
        void FillRequest() => _request = _queue.Dequeue();
        
        void TickRequests() {
            Assert.IsTrue(_request.HasValue, "Request cannot be null");
            
            var request = _request.Value;
            
            bool isEntry = request.EntryCondition.Invoke();
            bool isOverTime = _time > request.RequestingTime.Invoke();

            if (isOverTime) {
                request.Failed?.Invoke();
                
                _request = null;
            }
            else if (isEntry) {
                _event?.End?.Invoke();
                request.Success?.Invoke();
                
                _event = request.Events.CheckSelf();
                
                // Check for others do their entry
                while (_queue.Count > 0)
                {
                    var queueReq = _queue.Peek();
                    if (!queueReq.EntryCondition.Invoke())
                        break;
                    
                    queueReq.Success?.Invoke();
                    _event = _queue.Dequeue().Events.CheckSelf();
                }

                _request = null;
                _time = 0f;
                _eventTime = 0f;
            }
        }
        
        void TickEvent() {
            var e = _event!.Value;
                
            float callbacksTime = e.CallbacksTime.Invoke();
            float clampedTime = Mathf.Clamp(_eventTime, 0, callbacksTime);
            float progress = clampedTime / callbacksTime;
            
            if (e.Until != null && !e.Until.Invoke()) 
                EndState();
            else if(_eventTime > callbacksTime) 
                EndState();
            
            e.Tick?.Invoke(progress);

            return;

            void EndState() {
                e.Tick?.Invoke(progress);
                e.TickFixed?.Invoke(progress);
                e.End?.Invoke();
                    
                _event = null;
            }
        }

        public void TickFixed() {
            if (!_event.HasValue) 
                OnEmptyFixedTick?.Invoke();
            
            if (_event.HasValue) {
                var e = _event.Value;

                float callbacksTime = e.CallbacksTime.Invoke();
                float clampedTime = Mathf.Clamp(_eventTime, 0f, callbacksTime);
                float progress = clampedTime / callbacksTime;
                e.TickFixed?.Invoke(progress);
            }
        }
        
        void RunRequests(params RequestData[] requests) {
            _request?.Interrupt?.Invoke();
            _request = null;
            _queue.Clear();
            
            _time = 0f;

            foreach (var req in requests) 
                _queue.Enqueue(req);
        }

#region As Methods
        public void AsSingle(RequestData request) => RunRequests(request);
        public void AsSequence(params RequestData[] requests) {
            Assert.IsTrue(requests.Length > 1, "The number of requests must be greater than 1, otherwise a sequence makes no sense");
            
            RunRequests(requests);
        }
        
        
#endregion
    }
}



