using System.Text.Json;
using System.Text.Json.Serialization;
using VRCLearn.Core.Projects;
using VRCLearn.Core.Repositories;

namespace VRCLearn.Core.Vpm;

/// <summary>本程序的 <c>settings.json</c>。</summary>
public sealed class LauncherSettings : IJsonOnDeserialized
{
    [JsonPropertyName("userRepos")]
    public List<UserRepoSetting> UserRepos { get; set; } = [];

    [JsonPropertyName("userProjects")]
    public List<string> UserProjects { get; set; } = [];

    /// <summary>分类的定义顺序也是项目行和筛选器的展示顺序。</summary>
    [JsonPropertyName("projectCategories")]
    [JsonConverter(typeof(CategoryNamesConverter))]
    public List<string> ProjectCategories { get; set; } = [];

    [JsonPropertyName("projectCategoryAssignments")]
    [JsonConverter(typeof(CategoryAssignmentsConverter))]
    public Dictionary<string, List<string>> ProjectCategoryAssignments { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>备份放哪儿。空表示用数据目录下的 Backup/。</summary>
    [JsonPropertyName("projectBackupPath")]
    public string ProjectBackupPath { get; set; } = "";

    /// <summary>Unity Hub 可执行文件或所在目录。空表示自己去注册表和默认路径找。</summary>
    [JsonPropertyName("pathToUnityHub")]
    public string UnityHubPath { get; set; } = "";

    /// <summary>手动指定的 Unity 编辑器（可执行文件的绝对路径）。</summary>
    [JsonPropertyName("unityEditors")]
    public List<string> UnityEditors { get; set; } = [];

    /// <summary>Unity 大版本 → 编辑器路径，如 <c>"2022"</c>。</summary>
    [JsonPropertyName("preferredUnityEditors")]
    public Dictionary<string, string> PreferredUnityEditors { get; set; } = [];

    /// <summary>装/升级包的时候要不要接受预发布版本。</summary>
    [JsonPropertyName("showPrereleasePackages")]
    public bool ShowPrereleasePackages { get; set; }

    /// <summary>不认识但要原样留住的键。</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Rest { get; set; } = [];

    /// <summary>用户包目录（绝对路径），每个里面放一个 <c>package.json</c>。</summary>
    [JsonPropertyName("userPackageFolders")]
    public List<string> UserPackageFolders { get; set; } = [];

    /// <summary>新建项目默认放到哪儿。空表示用 <see cref="EffectiveProjectPath"/> 算出来的那个。</summary>
    [JsonPropertyName("defaultProjectPath")]
    public string DefaultProjectPath { get; set; } = "";

    /// <summary>没设过默认项目路径时落在哪儿：<c>我的文档\VRCLearn\Projects</c>。</summary>
    public static string FallbackProjectPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "VRCLearn",
        "Projects");

    /// <summary>算出来的，不是设置。</summary>
    [JsonIgnore]
    public string EffectiveProjectPath =>
        string.IsNullOrWhiteSpace(DefaultProjectPath) ? FallbackProjectPath : DefaultProjectPath;

    public bool ContainsRepo(Uri url, string? id) =>
        UserRepos.Any(x => x.Url == url)
        || (id is not null && UserRepos.Any(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase)));

    /// <summary>合法 JSON 里把某一项写成 <c>null</c> 是允许的，落到对象上不能留 null。</summary>
    void IJsonOnDeserialized.OnDeserialized()
    {
        UserRepos = [.. (UserRepos ?? []).Where(x => x is not null)];

        foreach (var repo in UserRepos)
        {
            repo.Headers = RepositoryHeaders.Clean(repo.Headers ?? []);
        }

        UserProjects ??= [];
        NormalizeCategories();
        UnityEditors ??= [];
        PreferredUnityEditors ??= [];
        UserPackageFolders ??= [];
        Rest ??= [];
        ProjectBackupPath ??= "";
        UnityHubPath ??= "";
        DefaultProjectPath ??= "";
    }

    private void NormalizeCategories()
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        ProjectCategories = [.. (ProjectCategories ?? [])
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Where(name => !CategoryDraft.IsReserved(name))
            .Distinct(comparer)];

        var assignments = ProjectCategoryAssignments;
        ProjectCategoryAssignments = new(comparer);
        if (assignments is null || assignments.Count == 0 || ProjectCategories.Count == 0)
        {
            return;
        }

        foreach (var path in UserProjects)
        {
            if (string.IsNullOrWhiteSpace(path) || !assignments.TryGetValue(path, out var names) || names is null)
            {
                continue;
            }

            var selected = names.Select(name => name?.Trim()).ToHashSet(comparer);
            var ordered = ProjectCategories.FindAll(selected.Contains);
            if (ordered.Count > 0)
            {
                ProjectCategoryAssignments[path] = ordered;
            }
        }
    }
}
