namespace MHServerEmu.WebFrontend.Models
{
    public sealed class ConfigEditorResponse
    {
        public string ConfigOverridePath { get; init; }
        public string ConfigPath { get; init; }
        public string RestartNotice { get; init; }
        public List<ConfigEditorSectionModel> Sections { get; init; } = new();
    }

    public sealed class ConfigEditorSectionModel
    {
        public string Name { get; init; }
        public string Label { get; init; }
        public List<ConfigEditorFieldModel> Fields { get; init; } = new();
    }

    public sealed class ConfigEditorFieldModel
    {
        public string Key { get; init; }
        public string Label { get; init; }
        public string ValueType { get; init; }
        public string Description { get; init; }
        public string DefaultValue { get; init; }
        public string BaseValue { get; init; }
        public string OverrideValue { get; init; }
        public string EffectiveValue { get; init; }
        public bool IsOverridden { get; init; }
        public string[] EnumOptions { get; init; }
        public string[] EnumOptionLabels { get; init; }
    }

    public sealed class ConfigEditorSaveRequest
    {
        public List<ConfigEditorSectionOverrideModel> Sections { get; init; } = new();
    }

    public sealed class ConfigEditorSectionOverrideModel
    {
        public string Name { get; init; }
        public List<ConfigEditorFieldOverrideModel> Fields { get; init; } = new();
    }

    public sealed class ConfigEditorFieldOverrideModel
    {
        public string Key { get; init; }
        public bool IsOverridden { get; init; }
        public string Value { get; init; }
    }

    public sealed class ConfigEditorSaveResponse
    {
        public bool Success { get; init; }
        public string Message { get; init; }
        public int OverrideCount { get; init; }
    }
}
