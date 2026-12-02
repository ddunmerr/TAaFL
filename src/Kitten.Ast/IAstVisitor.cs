namespace Kitten.Ast;

/// <summary>
/// Посетитель AST языка Kitten.
/// Обход выполняется методом двойной диспетчеризации: node.Accept(visitor).
/// </summary>
public interface IAstVisitor
{
    /// <summary>Посещает корень программы.</summary>
    void Visit(ProgramNode node);

    /// <summary>Посещает объявление функции main.</summary>
    void Visit(MainFunctionDeclaration node);

    /// <summary>Посещает блок инструкций.</summary>
    void Visit(BlockStatement node);

    /// <summary>Посещает инструкцию вывода.</summary>
    void Visit(PrintStatement node);

    /// <summary>Посещает выражение как инструкцию.</summary>
    void Visit(ExpressionStatement node);

    /// <summary>Посещает литерал целого числа.</summary>
    void Visit(IntegerLiteralExpression node);

    /// <summary>Посещает унарную операцию.</summary>
    void Visit(UnaryExpression node);

    /// <summary>Посещает бинарную операцию.</summary>
    void Visit(BinaryExpression node);

    /// <summary>Посещает вызов readInt.</summary>
    void Visit(ReadIntCallExpression node);

    /// <summary>Посещает вызов min.</summary>
    void Visit(MinCallExpression node);

    /// <summary>Посещает вызов max.</summary>
    void Visit(MaxCallExpression node);

    /// <summary>Посещает вызов sqr.</summary>
    void Visit(SqrCallExpression node);
}