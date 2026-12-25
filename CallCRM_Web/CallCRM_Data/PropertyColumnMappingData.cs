using CallerIDEntities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace CallCRM_Data
{
    public class PropertyColumnMappingData
    {
        public PropertyColumnMappingData()
        {
        }

        public PropertyColumnMappingData(PropertyInfo propertyInfo)
        {
            PropertyInfo = propertyInfo;
            PropertyName = propertyInfo.Name;

            var importData =
                propertyInfo.GetCustomAttribute<ImportDataAttribute>(true);

            Ignore = importData?.Ignore == true;

            Label = PropertyName;
        }

        public string PropertyName { get; set; }

        public string Label { get; set; }

        public string ColumnName { get; set; }

        public bool Ignore { get; set; }

        public bool IsMapped =>
            !string.IsNullOrWhiteSpace(ColumnName);

        [Newtonsoft.Json.JsonIgnore]
        public PropertyInfo PropertyInfo { get; set; }

        [Newtonsoft.Json.JsonIgnore]
        public List<string> Columns { get; set; } = new();

        public void SetPropertyValue(
            object importObject,
            object value)
        {
            if (importObject == null)
                throw new ArgumentNullException(nameof(importObject));

            if (string.IsNullOrWhiteSpace(PropertyName))
                throw new InvalidOperationException(
                    "Property name is missing.");

            if (value == null ||
                value is string text && string.IsNullOrWhiteSpace(text))
                return;

            if (PropertyInfo == null)
            {
                if (importObject is IDynamic dynamicObject)
                {
                    dynamicObject.SetPropertyValue(
                        PropertyName,
                        value);

                    return;
                }

                throw new InvalidOperationException(
                    $"Entity does not support dynamic property '{PropertyName}'.");
            }

            Type targetType =
                Nullable.GetUnderlyingType(PropertyInfo.PropertyType)
                ?? PropertyInfo.PropertyType;

            object convertedValue;

            try
            {
                if (targetType == typeof(Guid))
                {
                    convertedValue = Guid.Parse(value.ToString()!);
                }
                else if (targetType.IsEnum)
                {
                    convertedValue = Enum.Parse(
                        targetType,
                        value.ToString()!,
                        ignoreCase: true);
                }
                else
                {
                    convertedValue = Convert.ChangeType(
                        value,
                        targetType,
                        CultureInfo.CurrentCulture);
                }

                if (convertedValue is DateTime date &&
                    date < new DateTime(1753, 1, 1))
                {
                    throw new FormatException(
                        $"Date '{date:d}' is outside the supported SQL datetime range.");
                }

                PropertyInfo.SetValue(
                    importObject,
                    convertedValue);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Cannot convert value '{value}' for property '{PropertyName}'.",
                    ex);
            }
        }
    }
}