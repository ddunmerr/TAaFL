using Kitten.Ast.Statements;

namespace Kitten.Ast;

/// <summary>
/// Посетитель AST языка Kitten.
/// </summary>
public interface IAstVisitor
{
    /// <summary>
    /// Посещает корень программы.
    /// </summary>
    void Visit(ProgramNode node);

    /// <summary>
    /// Посещает объявление функции.
    /// </summary>
    void Visit(FunctionDeclaration node);

    /// <summary>
    /// Посещает объявление переменной.
    /// </summary>
    void Visit(VariableDeclaration node);

    /// <summary>
    /// Посещает блок инструкций.
    /// </summary>
    void Visit(BlockStatement node);

    /// <summary>
    /// Посещает инструкцию возврата.
    /// </summary>
    void Visit(ReturnStatement node);

    /// <summary>
    /// Посещает выражение как инструкцию.
    /// </summary>
    void Visit(ExpressionStatement node);

    /// <summary>
    /// Посещает литерал целого числа.
    /// </summary>
    void Visit(IntegerLiteralExpression node);

    /// <summary>
    /// Посещает унарную операцию.
    /// </summary>
    void Visit(UnaryExpression node);

    /// <summary>
    /// Посещает бинарную операцию.
    /// </summary>
    void Visit(BinaryExpression node);

    /// <summary>
    /// Посещает чтение переменной.
    /// </summary>
    void Visit(VariableReferenceExpression node);

    /// <summary>
    /// Посещает присваивание.
    /// </summary>
    void Visit(AssignmentExpression node);

    /// <summary>
    /// Посещает вызов функции.
    /// </summary>
    void Visit(FunctionCallExpression node);

    /// <summary>
    /// Посещает условную инструкцию.
    /// </summary>
    void Visit(IfStatement node);

    /// <summary>
    /// Посещает цикл while.
    /// </summary>
    void Visit(WhileStatement node);

    /// <summary>
    /// Посещает цикл for.
    /// </summary>
    void Visit(ForStatement node);

    /// <summary>
    /// Посещает break.
    /// </summary>
    void Visit(BreakStatement node);

    /// <summary>
    /// Посещает continue.
    /// </summary>
    void Visit(ContinueStatement node);

    /// <summary>
    /// Посещает булев литерал.
    /// </summary>
    void Visit(BooleanLiteralExpression node);

    /// <summary>
    /// Посещает литерал числа с плавающей точкой.
    /// </summary>
    void Visit(FloatLiteralExpression node);
}