using Kitten.Ast;
using Kitten.Ast.Statements;

namespace Kitten.Semantics;

/// <summary>
/// Базовый проход семантики: реализует обход дерева.
/// </summary>
public abstract class AbstractPass : IAstVisitor
{
    /// <summary>
    /// Обходит объявления программы.
    /// </summary>
    public virtual void Visit(ProgramNode node)
    {
        foreach (VariableDeclaration g in node.Globals)
        {
            g.Accept(this);
        }

        foreach (FunctionDeclaration f in node.Functions)
        {
            f.Accept(this);
        }
    }

    /// <summary>
    /// Обходит тело функции.
    /// </summary>
    public virtual void Visit(FunctionDeclaration node)
    {
        node.Body.Accept(this);
    }

    /// <summary>
    /// Обходит инициализатор.
    /// </summary>
    public virtual void Visit(VariableDeclaration node)
    {
        node.Initializer.Accept(this);
    }

    /// <summary>
    /// Обходит инструкции блока.
    /// </summary>
    public virtual void Visit(BlockStatement node)
    {
        foreach (Statement s in node.Statements)
        {
            s.Accept(this);
        }
    }

    /// <summary>
    /// Обходит значение return.
    /// </summary>
    public virtual void Visit(ReturnStatement node)
    {
        node.Value?.Accept(this);
    }

    /// <summary>
    /// Обходит выражение инструкции.
    /// </summary>
    public virtual void Visit(ExpressionStatement node)
    {
        node.Expression.Accept(this);
    }

    /// <summary>
    /// Литерал: обход не требуется.
    /// </summary>
    public virtual void Visit(IntegerLiteralExpression node)
    {
    }

    /// <summary>
    /// Обходит операнд.
    /// </summary>
    public virtual void Visit(UnaryExpression node)
    {
        node.Operand.Accept(this);
    }

    /// <summary>
    /// Обходит операнды.
    /// </summary>
    public virtual void Visit(BinaryExpression node)
    {
        node.Left.Accept(this);
        node.Right.Accept(this);
    }

    /// <summary>
    /// Ссылка на переменную: обход не требуется.
    /// </summary>
    public virtual void Visit(VariableReferenceExpression node)
    {
    }

    /// <summary>
    /// Обходит правую часть присваивания.
    /// </summary>
    public virtual void Visit(AssignmentExpression node)
    {
        node.Value.Accept(this);
    }

    /// <summary>
    /// Обходит аргументы вызова.
    /// </summary>
    public virtual void Visit(FunctionCallExpression node)
    {
        foreach (Expression a in node.Arguments)
        {
            a.Accept(this);
        }
    }

    /// <summary>
    /// Обходит условие и ветки if.
    /// </summary>
    public virtual void Visit(IfStatement node)
    {
        node.Condition.Accept(this);
        node.ThenBranch.Accept(this);
        node.ElseBranch?.Accept(this);
    }

    /// <summary>
    /// Обходит условие и тело while.
    /// </summary>
    public virtual void Visit(WhileStatement node)
    {
        node.Condition.Accept(this);
        node.Body.Accept(this);
    }

    /// <summary>
    /// Обходит инициализацию, условие, шаг и тело for.
    /// </summary>
    public virtual void Visit(ForStatement node)
    {
        node.Init?.Accept(this);
        node.Condition?.Accept(this);
        node.Update?.Accept(this);
        node.Body.Accept(this);
    }

    /// <summary>
    /// Break: обход не требуется.
    /// </summary>
    public virtual void Visit(BreakStatement node)
    {
    }

    /// <summary>
    /// Continue: обход не требуется.
    /// </summary>
    public virtual void Visit(ContinueStatement node)
    {
    }

    /// <summary>
    /// Литерал: обход не требуется.
    /// </summary>
    public virtual void Visit(BooleanLiteralExpression node)
    {
    }

    /// <summary>
    /// Посещает литерал числа с плавающей точкой.
    /// </summary>
    public virtual void Visit(FloatLiteralExpression node)
    {
    }

    /// <summary>
    /// Создаёт ошибку семантики.
    /// </summary>
    protected static SemanticException Error(string message)
    {
        return new SemanticException(message);
    }
}