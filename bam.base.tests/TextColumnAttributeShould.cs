using Bam.Data;
using Bam.DependencyInjection;
using Bam.Test;

namespace Bam.Tests;

[UnitTestMenu("TextColumnAttribute should")]
public class TextColumnAttributeShould : UnitTestMenuContainer
{
    public TextColumnAttributeShould(ServiceRegistry serviceRegistry) : base(serviceRegistry)
    {
    }

    [UnitTest]
    public void AskForAnUnboundedTextColumnByDefault()
    {
        When.A<TextColumnAttribute>("declares a column with no maximum length",
            new TextColumnAttribute(),
            (attribute) => attribute)
        .TheTest
        .ShouldPass<TextColumnAttribute>((because, attribute) =>
        {
            because.ItsTrue("it is unbounded", attribute.IsUnbounded);
            because.ItsTrue($"it asks for the Text type ({attribute.DbDataType})", attribute.DbDataType == "Text");
            because.ItsTrue("with no length", attribute.DbMaxLength == string.Empty);
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void AskForAVarCharOfTheDeclaredLength()
    {
        When.A<TextColumnAttribute>("declares a column with a maximum length of 16000",
            new TextColumnAttribute { MaxLength = 16000 },
            (attribute) => attribute)
        .TheTest
        .ShouldPass<TextColumnAttribute>((because, attribute) =>
        {
            because.ItsTrue("it is bounded", !attribute.IsUnbounded);
            because.ItsTrue($"it asks for VarChar ({attribute.DbDataType})", attribute.DbDataType == "VarChar");
            because.ItsTrue($"of the declared length ({attribute.DbMaxLength})", attribute.DbMaxLength == "16000");
        })
        .SoBeHappy()
        .UnlessItFailed();
    }

    [UnitTest]
    public void RefuseANegativeMaxLength()
    {
        When.A<TextColumnAttribute>("sets a maximum length of -1",
            new TextColumnAttribute(),
            (attribute) =>
            {
                try
                {
                    attribute.MaxLength = -1;
                    return string.Empty;
                }
                catch (ArgumentOutOfRangeException ex)
                {
                    return ex.ParamName ?? "(no parameter name)";
                }
            })
        .TheTest
        .ShouldPass<string>((because, parameter) =>
            because.ItsTrue($"it refuses, naming MaxLength ({parameter})", parameter == "MaxLength"))
        .SoBeHappy()
        .UnlessItFailed();
    }
}
