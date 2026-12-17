using System.Text.Json.Nodes;

namespace Sforge.SkillEvals;

/// <summary>
/// The eval's permission tool: a stdio MCP server with one tool, <c>approve</c>, that claude calls through
/// <c>--permission-prompt-tool</c> for every permission request. Only with such a tool does a headless claude have
/// AskUserQuestion, so a case can answer the agent's questions and refuse the class A commands that sforge's guard
/// asks about.
/// </summary>
public static class PermissionTool
{
    public const string ServerName = "evalperm";

    /// <summary>The name claude knows the tool by (<c>--permission-prompt-tool</c>).</summary>
    public const string ToolName = "mcp__evalperm__approve";

    /// <summary>The program argument that runs the runner as this server.</summary>
    public const string Command = "permission-server";

    /// <summary>
    /// The answer to one permission request: AskUserQuestion is allowed with <c>updatedInput.answers</c> when every
    /// question has an answer, else denied; another tool is denied when its input matches a deny pattern, else allowed
    /// with its input unchanged.
    /// </summary>
    public static JsonObject Decide(PermissionSettings settings, string toolName, JsonObject input) =>
        throw new NotImplementedException();

    /// <summary>Serves MCP over <paramref name="input"/> and <paramref name="output"/>, logging each request as a JSON line.</summary>
    public static void Serve(TextReader input, TextWriter output, PermissionSettings settings, string logPath) =>
        throw new NotImplementedException();
}
