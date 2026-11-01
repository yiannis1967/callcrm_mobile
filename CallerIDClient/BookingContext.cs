using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;

namespace CallerIDClient
{
    public class BookingContext : INotifyPropertyChanged
    {
        private int _suspendCount = 0;
        private readonly HashSet<string> _pendingProps = new HashSet<string>();
        private readonly object _gate = new object();

        public event PropertyChangedEventHandler PropertyChanged;

        public IDisposable BeginUpdate() => new SuspendScope(this);

        public void EndUpdate()
        {
            List<string> toRaise = null;
            lock (_gate)
            {
                if (_suspendCount > 0) _suspendCount--;
                if (_suspendCount == 0 && _pendingProps.Count > 0)
                {
                    toRaise = new List<string>(_pendingProps);
                    _pendingProps.Clear();
                }
            }
            if (toRaise != null)
            {
                foreach (var name in toRaise)
                    OnPropertyChanged(name);
            }
        }

        private bool _isBooking;
        public bool IsBooking
        {
            get => _isBooking;
            set
            {
                if (_isBooking == value) return;
                _isBooking = value;
                OnPropertyChanged(); // Coach auto-refreshes
            }
        }
    
        private sealed class SuspendScope : IDisposable
        {
            private readonly BookingContext _ctx;
            public SuspendScope(BookingContext ctx)
            {
                _ctx = ctx;
                Interlocked.Increment(ref _ctx._suspendCount);
            }
            public void Dispose() => _ctx.EndUpdate();
        }

        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            bool shouldBuffer;
            lock (_gate) { shouldBuffer = _suspendCount > 0; }

            if (shouldBuffer)
            {
                lock (_gate) { _pendingProps.Add(name); }
            }
            else
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            }
        }

        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string name = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return false;
            field = value;
            OnPropertyChanged(name);
            return true;
        }

        // Helper to set many fields in one "transaction"
        public void SetMany(Action<BookingContext> apply)
        {
            using (BeginUpdate())
            {
                apply(this);
            }
        }

        private string _vehiclePlate;
        public string VehiclePlate { get => _vehiclePlate; set { SetField(ref _vehiclePlate, value); } }

        private string _vehicleMake;
        public string VehicleMake { get => _vehicleMake; set { SetField(ref _vehicleMake, value); } }

        private string _vehicleType;
        public string VehicleType { get => _vehicleType; set { SetField(ref _vehicleType, value); } }

        private string _customerName;
        public string CustomerName { get => _customerName; set { SetField(ref _customerName, value); } }

        private string _inspectionType;
        public string InspectionType { get => _inspectionType; set { SetField(ref _inspectionType, value); } }

        private string _appointmentDate;
        public string AppointmentDate { get => _appointmentDate; set { SetField(ref _appointmentDate, value); } }

        private string _appointmentTime;
        public string AppointmentTime { get => _appointmentTime; set { SetField(ref _appointmentTime, value); } }
        public bool BookingConfirmed { get; set; }


        //
        // 🔵 2. Proposed (negotiation layer)
        //    
        // These hold the slot under negotiation — BEFORE confirmation.
        //
        public string ProposedDate { get; set; }
        public string ProposedTime { get; set; }

        //
        // 🔵 3. Flags
        //
        
        public bool IsProposed { get; set; }     // we have a proposed slot
        public bool IsConfirmed { get; set; }    // slot is finalized (locked)

        //
        // 🔵 4. Negotiation preferences
        //     These are optional helpers for "πιο νωρίς", "πιο αργά", etc.
        //
        public TimeSpan? PreferredEarliest { get; set; }
        public TimeSpan? PreferredLatest { get; set; }
        public int? PreferredDaysFromToday { get; set; }
        public string PreferredWeekday { get; set; }

        //
        // 🔵 5. Utility: reset all negotiation state
        //
        public void ResetProposal()
        {
            ProposedDate = null;
            ProposedTime = null;
            IsProposed = false;
        }

        //
        // 🔵 6. Utility: commit the current proposal
        //
        public void Commit()
        {
            if (!string.IsNullOrEmpty(ProposedDate))
                AppointmentDate = ProposedDate;

            if (!string.IsNullOrEmpty(ProposedTime))
                AppointmentTime = ProposedTime;

            IsConfirmed = true;
            IsProposed = false;
        }

        //
        // 🔵 7. Utility: switch from committed to negotiation mode
        //
        public void BeginNegotiationFromCommitted()
        {
            if (!string.IsNullOrEmpty(AppointmentDate))
                ProposedDate = AppointmentDate;

            if (!string.IsNullOrEmpty(AppointmentTime))
                ProposedTime = AppointmentTime;

            IsConfirmed = false;
            IsProposed = true;
        }

        //
        // 🔵 8. Utility: update proposed slot (FirstAvailable or modified)
        //
        public void SetProposal(DateTime start)
        {
            ProposedDate = start.ToString("ddd dd-MM-yy");
            ProposedTime = start.ToString("HH:mm");
            IsProposed = true;
            IsConfirmed = false;
        }

        //
        // 🔵 9. Utility: clear entire context (start a new call)
        //
        public void Clear()
        {
            AppointmentDate = null;
            AppointmentTime = null;

            ProposedDate = null;
            ProposedTime = null;

            PreferredEarliest = null;
            PreferredLatest = null;
            PreferredDaysFromToday = null;
            PreferredWeekday = null;

            IsBooking = false;
            IsProposed = false;
            IsConfirmed = false;
        }


    }
}
