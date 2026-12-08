#region Copyright
/* ******************************************************************** *
 *                    Copyright (C) 2026, DataBank IMX                  *
 *                                                                      *
 * All rights reserved                                                  *
 *                                                                      *
 * For further information consult:                                     *
 *  - The DataBank IMX End User License Agreement (EULA)                *
 *    or                                                                *
 *  - DataBank IMX Intellectual Property Statement                      *
 *                                                                      *
 * Above referenced documents available upon request from:              *
 *     development@databankimx.com                                      *
 *                                                                      *
 * ******************************************************************** */
#endregion

#region Using Directives
using System;
using System.Collections.Generic;
using System.Linq;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Highlighting;
#endregion

namespace LessonRunner.Wpf;

/// <summary>
/// The kinds of text the code highlighter recognizes. Each kind is drawn in its own theme color.
/// </summary>
internal enum CodeTokenKind
{
    /// <summary>Text with no special meaning.</summary>
    Plain,

    /// <summary>A comment.</summary>
    Comment,

    /// <summary>A quoted string, character, or CDATA section.</summary>
    String,

    /// <summary>A number.</summary>
    Number,

    /// <summary>A language keyword, preprocessor directive, or DOCTYPE.</summary>
    Keyword,

    /// <summary>A type name.</summary>
    Type,

    /// <summary>A markup tag name, such as the name in &lt;Button&gt;, or an XML declaration.</summary>
    Tag,

    /// <summary>A markup attribute name, such as Content in Content="...".</summary>
    Attribute,

    /// <summary>A variable.</summary>
    Variable,
}

/// <summary>
/// A piece of code and the kind of text it is.
/// </summary>
/// <param name="Text">The text of the token. It can span several lines.</param>
/// <param name="Kind">The kind of text.</param>
internal readonly record struct CodeToken(string Text, CodeTokenKind Kind);

/// <summary>
/// Splits the code of a fenced block into colored tokens, using the AvalonEdit syntax definitions the editor already uses.
/// </summary>
/// <remarks>
/// AvalonEdit ships definitions for C#, C++, CSS, HTML, XML, XAML, JavaScript, Java, JSON, PowerShell, and Python. A fence in any other
/// language, or a language without a definition, is returned as plain text. Each highlighted section is mapped to a token kind by the
/// name of its color, so the colors come from the theme rather than from the definition files.
/// </remarks>
internal static class CodeHighlighter
{
    #region Fields
    // Fence names, and common aliases, mapped to a file extension that AvalonEdit knows. The extension selects the definition.
    private static readonly Dictionary<string, string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["csharp"] = ".cs",
        ["cs"] = ".cs",
        ["c#"] = ".cs",
        ["javascript"] = ".js",
        ["js"] = ".js",
        ["typescript"] = ".js",
        ["ts"] = ".js",
        ["json"] = ".json",
        ["python"] = ".py",
        ["py"] = ".py",
        ["powershell"] = ".ps1",
        ["pwsh"] = ".ps1",
        ["ps1"] = ".ps1",
        ["sql"] = ".sql",
        ["css"] = ".css",
        ["java"] = ".java",
        ["cpp"] = ".cpp",
        ["c++"] = ".cpp",
        ["c"] = ".cpp",
        ["html"] = ".html",
        ["razor"] = ".html",
        ["cshtml"] = ".html",
        ["xml"] = ".xml",
        ["xaml"] = ".xaml",
        ["svg"] = ".xml",
    };
    #endregion

    #region Public Methods
    /// <summary>
    /// Splits code into tokens for the given fence language. A null, unknown, or unsupported language returns the whole code as one plain token.
    /// </summary>
    /// <param name="code">The code to split. Lines are separated by '\n'.</param>
    /// <param name="language">The language name from the fence, such as csharp or xml.</param>
    /// <returns>The tokens, in order. Joining their text gives back the code.</returns>
    public static IReadOnlyList<CodeToken> Tokenize(string code, string? language)
    {
        ArgumentNullException.ThrowIfNull(code);

        var definition = FindDefinition(language);
        if (definition is null || code.Length == 0)
        {
            return new List<CodeToken> { new(code, CodeTokenKind.Plain) };
        }

        // Each character gets one kind. AvalonEdit's sections can nest (an attribute value sits inside its tag), so the sections
        // are applied from the outside in: an outer section is applied first, and the inner section that starts later replaces it.
        var kinds = new CodeTokenKind[code.Length];
        var document = new TextDocument(code);
        using var highlighter = new DocumentHighlighter(document, definition);

        for (var number = 1; number <= document.LineCount; number++)
        {
            var sections = highlighter.HighlightLine(number).Sections
                .OrderBy(section => section.Offset)
                .ThenByDescending(section => section.Length);

            foreach (var section in sections)
            {
                var kind = KindFor(section.Color?.Name);
                if (kind == CodeTokenKind.Plain || section.Length <= 0)
                {
                    continue;
                }

                var end = Math.Min(section.Offset + section.Length, code.Length);
                for (var index = section.Offset; index < end; index++)
                {
                    kinds[index] = kind;
                }
            }
        }

        // Join neighboring characters of the same kind into one token.
        var tokens = new List<CodeToken>();
        var start = 0;
        for (var index = 1; index <= code.Length; index++)
        {
            if (index == code.Length || kinds[index] != kinds[start])
            {
                tokens.Add(new CodeToken(code[start..index], kinds[start]));
                start = index;
            }
        }

        return tokens;
    }
    #endregion

    #region Private Methods
    // Finds the AvalonEdit definition for a fence language, or null when there is none.
    private static IHighlightingDefinition? FindDefinition(string? language)
    {
        if (language is null || !Extensions.TryGetValue(language.Trim(), out var extension))
        {
            return null;
        }

        return HighlightingManager.Instance.GetDefinitionByExtension(extension);
    }

    // Maps the name of an AvalonEdit color to a token kind. The checks go from the most specific to the least, so that
    // "AttributeValue" is a string and "AttributeName" is an attribute. The XML names come from AvalonEdit's XML-Mode definition.
    private static CodeTokenKind KindFor(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return CodeTokenKind.Plain;
        }

        if (Has(name, "Comment"))
        {
            return CodeTokenKind.Comment;
        }

        // Keywords come before strings, because C# names such as ValueTypeKeywords contain "Value".
        if (Has(name, "Keyword") || Has(name, "Modifiers") || Has(name, "Visibility") || Has(name, "Entity") || Has(name, "DocType") || Has(name, "Directive") || Has(name, "Preprocessor"))
        {
            return CodeTokenKind.Keyword;
        }

        if (Has(name, "String") || Has(name, "Char") || Has(name, "Value") || Has(name, "CData"))
        {
            return CodeTokenKind.String;
        }

        if (Has(name, "Number") || Has(name, "Digit"))
        {
            return CodeTokenKind.Number;
        }

        if (Has(name, "Attribute"))
        {
            return CodeTokenKind.Attribute;
        }

        if (Has(name, "Tag") || Has(name, "Element") || Has(name, "Declaration"))
        {
            return CodeTokenKind.Tag;
        }

        if (Has(name, "Variable"))
        {
            return CodeTokenKind.Variable;
        }

        if (Has(name, "Type") || Has(name, "Class") || Has(name, "Struct"))
        {
            return CodeTokenKind.Type;
        }

        return CodeTokenKind.Plain;
    }

    // Whether a color name contains a word, ignoring case.
    private static bool Has(string name, string word) =>
        name.Contains(word, StringComparison.OrdinalIgnoreCase);
    #endregion
}
