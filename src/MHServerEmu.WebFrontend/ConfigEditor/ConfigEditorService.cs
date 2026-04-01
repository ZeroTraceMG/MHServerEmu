using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using MHServerEmu.Core.Config;
using MHServerEmu.Core.Helpers;
using MHServerEmu.WebFrontend.Models;

namespace MHServerEmu.WebFrontend.ConfigEditor
{
    public static partial class ConfigEditorService
    {
        private sealed class IniSnapshot
        {
            public Dictionary<string, string> Values { get; } = new(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, string> Comments { get; } = new(StringComparer.OrdinalIgnoreCase);
            public List<string> SectionOrder { get; } = new();
        }

        private sealed class ConfigDefinition
        {
            public string SectionName { get; init; }
            public string Label { get; init; }
            public List<FieldDefinition> Fields { get; init; } = new();
        }

        private sealed class FieldDefinition
        {
            public string SectionName { get; init; }
            public string Key { get; init; }
            public string Label { get; init; }
            public Type PropertyType { get; init; }
            public string ValueType { get; init; }
            public string Description { get; init; }
            public string DefaultValue { get; init; }
            public string[] EnumOptions { get; init; }
            public string[] EnumOptionLabels { get; init; }
        }

        private static readonly object SyncRoot = new();

        public static ConfigEditorResponse GetEditorState()
        {
            lock (SyncRoot)
            {
                string configPath = Path.Combine(FileHelper.ServerRoot, "Config.ini");
                string overridePath = Path.Combine(FileHelper.ServerRoot, "ConfigOverride.ini");

                IniSnapshot baseSnapshot = ParseIniSnapshot(configPath);
                IniSnapshot overrideSnapshot = ParseIniSnapshot(overridePath);

                List<ConfigDefinition> definitions = BuildDefinitions(baseSnapshot);

                ConfigEditorResponse response = new()
                {
                    ConfigPath = configPath,
                    ConfigOverridePath = overridePath,
                    RestartNotice = "Changes are written to ConfigOverride.ini. Most settings require a server restart to fully apply.",
                };

                foreach (ConfigDefinition definition in definitions)
                {
                    ConfigEditorSectionModel section = new()
                    {
                        Name = definition.SectionName,
                        Label = definition.Label,
                    };

                    foreach (FieldDefinition fieldDefinition in definition.Fields)
                    {
                        string fieldLookupKey = MakeLookupKey(fieldDefinition.SectionName, fieldDefinition.Key);

                        baseSnapshot.Values.TryGetValue(fieldLookupKey, out string baseValue);
                        overrideSnapshot.Values.TryGetValue(fieldLookupKey, out string overrideValue);

                        section.Fields.Add(new ConfigEditorFieldModel()
                        {
                            Key = fieldDefinition.Key,
                            Label = fieldDefinition.Label,
                            ValueType = fieldDefinition.ValueType,
                            Description = fieldDefinition.Description,
                            DefaultValue = fieldDefinition.DefaultValue,
                            BaseValue = baseValue ?? fieldDefinition.DefaultValue,
                            OverrideValue = overrideValue,
                            EffectiveValue = overrideValue ?? baseValue ?? fieldDefinition.DefaultValue,
                            IsOverridden = string.IsNullOrWhiteSpace(overrideValue) == false,
                            EnumOptions = fieldDefinition.EnumOptions,
                            EnumOptionLabels = fieldDefinition.EnumOptionLabels,
                        });
                    }

                    response.Sections.Add(section);
                }

                return response;
            }
        }

        public static ConfigEditorSaveResponse SaveOverrides(ConfigEditorSaveRequest request)
        {
            lock (SyncRoot)
            {
                if (request == null)
                    return new() { Success = false, Message = "Missing request body." };

                string configPath = Path.Combine(FileHelper.ServerRoot, "Config.ini");
                string overridePath = Path.Combine(FileHelper.ServerRoot, "ConfigOverride.ini");

                IniSnapshot baseSnapshot = ParseIniSnapshot(configPath);
                List<ConfigDefinition> definitions = BuildDefinitions(baseSnapshot);

                Dictionary<string, ConfigDefinition> sectionDefinitions = definitions.ToDictionary(section => section.SectionName, StringComparer.OrdinalIgnoreCase);
                Dictionary<string, string> normalizedOverrides = new(StringComparer.OrdinalIgnoreCase);

                foreach (ConfigEditorSectionOverrideModel sectionRequest in request.Sections ?? Enumerable.Empty<ConfigEditorSectionOverrideModel>())
                {
                    if (sectionRequest == null || string.IsNullOrWhiteSpace(sectionRequest.Name))
                        continue;

                    if (sectionDefinitions.TryGetValue(sectionRequest.Name, out ConfigDefinition sectionDefinition) == false)
                        continue;

                    Dictionary<string, FieldDefinition> fieldDefinitions = sectionDefinition.Fields.ToDictionary(field => field.Key, StringComparer.OrdinalIgnoreCase);

                    foreach (ConfigEditorFieldOverrideModel fieldRequest in sectionRequest.Fields ?? Enumerable.Empty<ConfigEditorFieldOverrideModel>())
                    {
                        if (fieldRequest == null || string.IsNullOrWhiteSpace(fieldRequest.Key))
                            continue;

                        if (fieldDefinitions.TryGetValue(fieldRequest.Key, out FieldDefinition fieldDefinition) == false)
                            continue;

                        if (fieldRequest.IsOverridden == false)
                            continue;

                        if (TryNormalizeValue(fieldDefinition.PropertyType, fieldRequest.Value, out string normalizedValue) == false)
                        {
                            return new()
                            {
                                Success = false,
                                Message = $"Invalid value for {sectionDefinition.SectionName}.{fieldDefinition.Key}",
                            };
                        }

                        normalizedOverrides[MakeLookupKey(sectionDefinition.SectionName, fieldDefinition.Key)] = normalizedValue;
                    }
                }

                StringBuilder builder = new();
                int overrideCount = 0;

                foreach (ConfigDefinition definition in definitions)
                {
                    List<(string Key, string Value)> overridesForSection = new();

                    foreach (FieldDefinition fieldDefinition in definition.Fields)
                    {
                        string lookupKey = MakeLookupKey(definition.SectionName, fieldDefinition.Key);
                        if (normalizedOverrides.TryGetValue(lookupKey, out string normalizedValue))
                            overridesForSection.Add((fieldDefinition.Key, normalizedValue));
                    }

                    if (overridesForSection.Count == 0)
                        continue;

                    builder.Append('[').Append(definition.SectionName).AppendLine("]");
                    foreach ((string key, string value) in overridesForSection)
                    {
                        builder.Append(key).Append('=').AppendLine(value);
                        overrideCount++;
                    }

                    builder.AppendLine();
                }

                File.WriteAllText(overridePath, builder.ToString());

                return new()
                {
                    Success = true,
                    Message = overrideCount > 0
                        ? $"Saved {overrideCount} override value(s) to ConfigOverride.ini."
                        : "Cleared all overrides. ConfigOverride.ini is now empty.",
                    OverrideCount = overrideCount,
                };
            }
        }

        private static List<ConfigDefinition> BuildDefinitions(IniSnapshot baseSnapshot)
        {
            List<Type> configTypes = DiscoverConfigTypes();
            Dictionary<string, int> sectionOrderLookup = new(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < baseSnapshot.SectionOrder.Count; i++)
                sectionOrderLookup[baseSnapshot.SectionOrder[i]] = i;

            return configTypes
                .Select(type => BuildDefinition(type, baseSnapshot))
                .OrderBy(definition => sectionOrderLookup.TryGetValue(definition.SectionName, out int order) ? order : int.MaxValue)
                .ThenBy(definition => definition.SectionName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static ConfigDefinition BuildDefinition(Type type, IniSnapshot baseSnapshot)
        {
            string sectionName = GetSectionName(type);
            object defaultInstance = Activator.CreateInstance(type);

            ConfigDefinition definition = new()
            {
                SectionName = sectionName,
                Label = SplitPascalCase(sectionName),
            };

            foreach (PropertyInfo property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                if (property.IsDefined(typeof(ConfigIgnoreAttribute)))
                    continue;

                string lookupKey = MakeLookupKey(sectionName, property.Name);
                baseSnapshot.Comments.TryGetValue(lookupKey, out string description);

                definition.Fields.Add(new FieldDefinition()
                {
                    SectionName = sectionName,
                    Key = property.Name,
                    Label = SplitPascalCase(property.Name),
                    PropertyType = property.PropertyType,
                    ValueType = GetValueType(property.PropertyType),
                    Description = description,
                    DefaultValue = ConvertValueToString(property.PropertyType, property.GetValue(defaultInstance)),
                    EnumOptions = GetEnumOptions(property.PropertyType),
                    EnumOptionLabels = GetEnumOptionLabels(property.PropertyType),
                });
            }

            return definition;
        }

        private static List<Type> DiscoverConfigTypes()
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(assembly =>
                {
                    try
                    {
                        return assembly.GetTypes();
                    }
                    catch (ReflectionTypeLoadException e)
                    {
                        return e.Types.Where(type => type != null);
                    }
                })
                .Where(type => type != null
                    && type.IsClass
                    && type.IsAbstract == false
                    && typeof(ConfigContainer).IsAssignableFrom(type)
                    && type != typeof(ConfigContainer))
                .Distinct()
                .ToList();
        }

        private static IniSnapshot ParseIniSnapshot(string path)
        {
            IniSnapshot snapshot = new();

            if (File.Exists(path) == false)
                return snapshot;

            string currentSection = string.Empty;
            List<string> commentBuffer = new();

            foreach (string rawLine in File.ReadLines(path))
            {
                string line = rawLine.Trim();

                if (string.IsNullOrWhiteSpace(line))
                {
                    if (commentBuffer.Count > 0)
                        commentBuffer.Add(string.Empty);
                    continue;
                }

                if (line.StartsWith(';'))
                {
                    commentBuffer.Add(line.TrimStart(';').Trim());
                    continue;
                }

                if (line.StartsWith('[') && line.EndsWith(']'))
                {
                    currentSection = line[1..^1].Trim();
                    if (snapshot.SectionOrder.Contains(currentSection, StringComparer.OrdinalIgnoreCase) == false)
                        snapshot.SectionOrder.Add(currentSection);
                    commentBuffer.Clear();
                    continue;
                }

                int separatorIndex = line.IndexOf('=');
                if (separatorIndex < 0 || string.IsNullOrWhiteSpace(currentSection))
                {
                    commentBuffer.Clear();
                    continue;
                }

                string key = line[..separatorIndex].Trim();
                string value = line[(separatorIndex + 1)..].Trim();
                string lookupKey = MakeLookupKey(currentSection, key);

                snapshot.Values[lookupKey] = value;

                string description = NormalizeComment(commentBuffer);
                if (string.IsNullOrWhiteSpace(description) == false)
                    snapshot.Comments[lookupKey] = description;

                commentBuffer.Clear();
            }

            return snapshot;
        }

        private static string NormalizeComment(List<string> commentBuffer)
        {
            if (commentBuffer == null || commentBuffer.Count == 0)
                return null;

            List<string> lines = new();
            StringBuilder paragraphBuilder = new();

            foreach (string line in commentBuffer)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    if (paragraphBuilder.Length > 0)
                    {
                        lines.Add(paragraphBuilder.ToString().Trim());
                        paragraphBuilder.Clear();
                    }
                    continue;
                }

                if (paragraphBuilder.Length > 0)
                    paragraphBuilder.Append(' ');

                paragraphBuilder.Append(line);
            }

            if (paragraphBuilder.Length > 0)
                lines.Add(paragraphBuilder.ToString().Trim());

            return lines.Count > 0 ? string.Join("\n", lines) : null;
        }

        private static string GetSectionName(Type type)
        {
            string sectionName = type.Name;
            if (sectionName.EndsWith("Config", StringComparison.OrdinalIgnoreCase))
                sectionName = sectionName[..^6];

            return sectionName;
        }

        private static string GetValueType(Type type)
        {
            if (type.IsEnum)
                return "enum";

            return Type.GetTypeCode(type) switch
            {
                TypeCode.Boolean => "bool",
                TypeCode.Int32 => "int",
                TypeCode.UInt32 => "uint",
                TypeCode.Int64 => "long",
                TypeCode.UInt64 => "ulong",
                TypeCode.Single => "float",
                TypeCode.String => "string",
                _ => "string",
            };
        }

        private static string[] GetEnumOptions(Type type)
        {
            if (type.IsEnum == false)
                return Array.Empty<string>();

            return Enum.GetValues(type)
                .Cast<object>()
                .Select(value => Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture))
                .ToArray();
        }

        private static string[] GetEnumOptionLabels(Type type)
        {
            return type.IsEnum ? Enum.GetNames(type) : Array.Empty<string>();
        }

        private static bool TryNormalizeValue(Type type, string value, out string normalizedValue)
        {
            normalizedValue = null;
            value ??= string.Empty;

            if (type.IsEnum)
            {
                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int enumValue))
                {
                    if (Enum.IsDefined(type, enumValue) == false)
                        return false;

                    normalizedValue = enumValue.ToString(CultureInfo.InvariantCulture);
                    return true;
                }

                if (Enum.TryParse(type, value, true, out object parsedEnum))
                {
                    normalizedValue = Convert.ToInt32(parsedEnum, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                    return true;
                }

                return false;
            }

            switch (Type.GetTypeCode(type))
            {
                case TypeCode.Boolean:
                    if (bool.TryParse(value, out bool boolValue) == false)
                        return false;
                    normalizedValue = boolValue ? "true" : "false";
                    return true;

                case TypeCode.Int32:
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intValue) == false)
                        return false;
                    normalizedValue = intValue.ToString(CultureInfo.InvariantCulture);
                    return true;

                case TypeCode.UInt32:
                    if (uint.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint uintValue) == false)
                        return false;
                    normalizedValue = uintValue.ToString(CultureInfo.InvariantCulture);
                    return true;

                case TypeCode.Int64:
                    if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long longValue) == false)
                        return false;
                    normalizedValue = longValue.ToString(CultureInfo.InvariantCulture);
                    return true;

                case TypeCode.UInt64:
                    if (ulong.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong ulongValue) == false)
                        return false;
                    normalizedValue = ulongValue.ToString(CultureInfo.InvariantCulture);
                    return true;

                case TypeCode.Single:
                    if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float floatValue) == false)
                        return false;
                    normalizedValue = floatValue.ToString(CultureInfo.InvariantCulture);
                    return true;

                case TypeCode.String:
                    normalizedValue = value;
                    return true;

                default:
                    return false;
            }
        }

        private static string ConvertValueToString(Type type, object value)
        {
            if (value == null)
                return string.Empty;

            if (type.IsEnum)
                return Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);

            return Type.GetTypeCode(type) switch
            {
                TypeCode.Boolean => ((bool)value) ? "true" : "false",
                TypeCode.Int32 => ((int)value).ToString(CultureInfo.InvariantCulture),
                TypeCode.UInt32 => ((uint)value).ToString(CultureInfo.InvariantCulture),
                TypeCode.Int64 => ((long)value).ToString(CultureInfo.InvariantCulture),
                TypeCode.UInt64 => ((ulong)value).ToString(CultureInfo.InvariantCulture),
                TypeCode.Single => ((float)value).ToString(CultureInfo.InvariantCulture),
                _ => value.ToString(),
            };
        }

        private static string MakeLookupKey(string section, string key)
        {
            return $"{section}.{key}";
        }

        private static string SplitPascalCase(string value)
        {
            return PascalCaseRegex().Replace(value, "$1 $2").Trim();
        }

        [GeneratedRegex("([a-z0-9])([A-Z])")]
        private static partial Regex PascalCaseRegex();
    }
}
