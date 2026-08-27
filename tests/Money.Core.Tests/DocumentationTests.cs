using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MoneyCore.Tests;

[TestClass]
public sealed class DocumentationTests
{
    [TestMethod]
    public void PublicApiDocumentation_IsSelfContainedAndDocumentsEveryParameter()
    {
        var documentationPath = Path.Combine(AppContext.BaseDirectory, "Money.Core.xml");
        Assert.IsTrue(File.Exists(documentationPath), $"Documentation file not found: {documentationPath}");

        var document = XDocument.Load(documentationPath);
        var members = document.Root?.Element("members")?.Elements("member").ToArray();
        Assert.IsNotNull(members);
        Assert.IsGreaterThan(0, members.Length);

        foreach (var member in members)
        {
            var memberName = member.Attribute("name")?.Value;
            Assert.IsNotNull(memberName);
            Assert.IsNotNull(member.Element("summary"), $"{memberName} has no summary.");
            Assert.IsNull(member.Element("inheritdoc"), $"{memberName} must contain self-contained documentation.");

            if (!memberName.StartsWith("M:", StringComparison.Ordinal))
            {
                continue;
            }

            var expectedParameterCount = CountParameters(memberName);
            var parameters = member.Elements("param").ToArray();
            Assert.HasCount(expectedParameterCount, parameters, $"{memberName} has incomplete parameter documentation.");
            Assert.IsTrue(
                parameters.All(static parameter => !string.IsNullOrWhiteSpace(parameter.Value)),
                $"{memberName} has an empty parameter description.");

            if (!memberName.Contains(".#ctor", StringComparison.Ordinal))
            {
                Assert.IsNotNull(member.Element("returns"), $"{memberName} has no return-value documentation.");
            }
        }
    }

    private static int CountParameters(string memberName)
    {
        var openParenthesis = memberName.IndexOf('(', StringComparison.Ordinal);
        if (openParenthesis < 0)
        {
            return 0;
        }

        var parameters = memberName.AsSpan(openParenthesis + 1, memberName.Length - openParenthesis - 2);
        if (parameters.IsEmpty)
        {
            return 0;
        }

        var count = 1;
        var nestingDepth = 0;
        foreach (var character in parameters)
        {
            switch (character)
            {
                case '{':
                case '[':
                    nestingDepth++;
                    break;
                case '}':
                case ']':
                    nestingDepth--;
                    break;
                case ',' when nestingDepth == 0:
                    count++;
                    break;
            }
        }

        return count;
    }
}
