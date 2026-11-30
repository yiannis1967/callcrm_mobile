using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Controls;


namespace CallCRM_Maui
{
    public enum BookingSlot
    {
        InspectionType,
        VehiclePlate,
        VehicleType,
        VehicleMake,
        CustomerName,
        AppointmentDate,
        AppointmentTime
    }

    public sealed class CoachSuggestion
    {
        public BookingSlot Slot { get; set; }
        public string NextPrompt { get; set; }
        public string Hint { get; set; }
        public string Reason { get; set; }
    }

    public static class BookingCoachEngine
    {
        private static readonly BookingSlot[] Priority =
        {
            BookingSlot.InspectionType,
            BookingSlot.VehiclePlate,
            BookingSlot.VehicleType,
            BookingSlot.AppointmentDate,
            BookingSlot.AppointmentTime,
            BookingSlot.CustomerName,
            BookingSlot.VehicleMake
        };

        public static (List<BookingSlot> missing, CoachSuggestion suggestion)
            Evaluate(BookingContext ctx)
        {
            var missing = new List<BookingSlot>();

            if (string.IsNullOrWhiteSpace(ctx.InspectionType))
                missing.Add(BookingSlot.InspectionType);

            if (string.IsNullOrWhiteSpace(ctx.VehiclePlate))
                missing.Add(BookingSlot.VehiclePlate);

            if (string.IsNullOrWhiteSpace(ctx.VehicleType))
                missing.Add(BookingSlot.VehicleType);

            if (string.IsNullOrWhiteSpace(ctx.AppointmentDate))
                missing.Add(BookingSlot.AppointmentDate);

            if (string.IsNullOrWhiteSpace(ctx.AppointmentTime))
                missing.Add(BookingSlot.AppointmentTime);

            if (string.IsNullOrWhiteSpace(ctx.CustomerName))
                missing.Add(BookingSlot.CustomerName);

            if (string.IsNullOrWhiteSpace(ctx.VehicleMake))
                missing.Add(BookingSlot.VehicleMake);

            // If nothing is missing → return empty
            if (missing.Count == 0)
                return (missing, null);

            // Choose the next slot
            var next = Priority.First(p => missing.Contains(p));
            var suggestion = BuildSuggestion(next);

            return (missing, suggestion);
        }

        private static CoachSuggestion BuildSuggestion(BookingSlot slot)
        {
            switch (slot)
            {
                case BookingSlot.InspectionType:
                    return new CoachSuggestion
                    {
                        Slot = slot,
                        Hint = "Τύπος ελέγχου",
                        NextPrompt = "Τι έλεγχο θέλετε να κάνουμε; ΚΤΕΟ, επανέλεγχο, καυσαέρια;",
                        Reason = "Χωρίς τύπο δεν μπορούμε να προτείνουμε ραντεβού."
                    };

                case BookingSlot.VehiclePlate:
                    return new CoachSuggestion
                    {
                        Slot = slot,
                        Hint = "Πινακίδα",
                        NextPrompt = "Ποια είναι η πινακίδα του οχήματος;",
                        Reason = "Χρειάζεται για να ανοίξει ο φάκελος του οχήματος."
                    };

                case BookingSlot.VehicleType:
                    return new CoachSuggestion
                    {
                        Slot = slot,
                        Hint = "Τύπος οχήματος",
                        NextPrompt = "Είναι επιβατικό, δίκυκλο, φορτηγό;",
                        Reason = "Ο τύπος ορίζει τη διάρκεια και την τιμή."
                    };

                case BookingSlot.AppointmentDate:
                    return new CoachSuggestion
                    {
                        Slot = slot,
                        Hint = "Ημέρα",
                        NextPrompt = "Ποια ημέρα σας βολεύει; Μπορώ να προτείνω διαθεσιμότητες.",
                        Reason = "Χωρίς ημέρα δεν μπορεί να γίνει πρόταση ώρας."
                    };

                case BookingSlot.AppointmentTime:
                    return new CoachSuggestion
                    {
                        Slot = slot,
                        Hint = "Ώρα",
                        NextPrompt = "Ποια ώρα σας βολεύει; Πρωί ή απόγευμα;",
                        Reason = "Με την ώρα κλειδώνει το ραντεβού."
                    };

                case BookingSlot.CustomerName:
                    return new CoachSuggestion
                    {
                        Slot = slot,
                        Hint = "Όνομα",
                        NextPrompt = "Σε ποιο όνομα να γίνει η καταχώρηση;",
                        Reason = "Χρειάζεται για την επιβεβαίωση ραντεβού."
                    };

                case BookingSlot.VehicleMake:
                    return new CoachSuggestion
                    {
                        Slot = slot,
                        Hint = "Μάρκα/μοντέλο",
                        NextPrompt = "Μάρκα και μοντέλο οχήματος;",
                        Reason = "Χρήσιμο για την τεχνική ομάδα."
                    };

                default:
                    return null;
            }
        }
    }


    public class BookingFieldVm : INotifyPropertyChanged
    {
        public string Label { get; set; }     // π.χ. "Ημερομηνία"

        private Brush _background = Brush.Transparent;
        public Brush Background
        {
            get => _background;
            set
            {
                _background = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Background)));
            }
        }



        private string _value;
        public string Value
        {
            get => _value;
            set { _value = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value))); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

}