#!/usr/bin/env python3
"""scope2.py <files...>: C#'s local-name rules, read from a real parse (tree-sitter), not from lines.

Catches what a syntax check cannot and Unity's compiler would:
  CS0136  a local, parameter or pattern variable named again in a nested scope of the same method, in EITHER order
          (C# gives a local its whole block, so a `float sf` further down a method collides with an `sf` in a loop above it);
  CS0128  the same name declared twice in one scope (two `if (x is Foo f)` in one block included: `if` conditions leak).
C# 8+ rules (Unity 6 compiles C# 9): a lambda or local function may shadow the names of the method around it, so each is its own
root. Scopes: block, switch block (a section's locals belong to the whole switch), switch section (its case patterns),
switch-expression arm, for/foreach/while/do/using/lock/fixed (their headers), catch. Expression variables (out var, is T x)
land in the nearest of those, walking past `if` (wide scope). Query expressions are skipped. Exit 1 when anything is found.
"""
import sys
import tree_sitter
import tree_sitter_c_sharp as tcs

LANG = tree_sitter.Language(tcs.language())
PARSER = tree_sitter.Parser(LANG)

FUNC = {'method_declaration', 'constructor_declaration', 'destructor_declaration', 'operator_declaration',
        'conversion_operator_declaration', 'accessor_declaration', 'local_function_statement', 'lambda_expression',
        'anonymous_method_expression', 'property_declaration', 'indexer_declaration', 'event_declaration', 'query_expression'}
SCOPE = {'block', 'switch_body', 'switch_section', 'switch_expression_arm', 'for_statement', 'foreach_statement',
         'while_statement', 'do_statement', 'using_statement', 'lock_statement', 'fixed_statement', 'catch_clause',
         'arrow_expression_clause'}
TOP = {'class_declaration', 'struct_declaration', 'record_declaration', 'interface_declaration', 'namespace_declaration',
       'file_scoped_namespace_declaration', 'compilation_unit', 'enum_declaration'}


def text(src, n):
    return src[n.start_byte:n.end_byte].decode('utf-8', 'replace')


def is_statement(n):
    return n.type == 'block' or n.type.endswith('_statement')


def parent_scope(n):
    """The scope a scope node sits in (None at a function's root)."""
    if n.type in FUNC:
        return None
    p = n.parent
    while p is not None:
        if p.type in FUNC or p.type in SCOPE:
            return p
        if p.type in TOP:
            return None
        p = p.parent
    return None


def stmt_scope(n):
    """Where a local declaration statement's names live: the nearest block, or the switch block for a switch section."""
    p = n.parent
    while p is not None:
        if p.type == 'switch_section':
            return p.parent  # switch_body
        if p.type in FUNC or p.type == 'block' or p.type in ('switch_body',):
            return p
        if p.type in SCOPE:
            return p
        if p.type in TOP:
            return None
        p = p.parent
    return None


def expr_scope(n):
    """Where an expression variable (out var x, is T x) lives."""
    came = n
    p = n.parent
    while p is not None:
        t = p.type
        if t in FUNC:
            return p
        if t == 'switch_section':
            return p.parent if is_statement(came) else p
        if t in ('block', 'switch_expression_arm', 'catch_clause', 'for_statement', 'foreach_statement', 'while_statement',
                 'do_statement', 'using_statement', 'lock_statement', 'fixed_statement', 'arrow_expression_clause', 'switch_body'):
            return p
        if t in TOP:
            return None
        came = p
        p = p.parent
    return None


def names_in(src, n):
    """Identifiers a designation or tuple pattern declares (discards dropped)."""
    out = []
    if n is None:
        return out
    if n.type == 'identifier':
        out.append(n)
        return out
    if n.type in ('tuple_pattern', 'parenthesized_variable_designation'):
        for c in n.named_children:
            out += names_in(src, c)
    return out


def misread_product(src, n):
    """tree-sitter reads `F(r.xMin * sx)` as a pointer-typed declaration `r.xMin* sx`. A declaration expression is only real as an
    `out` argument or inside a deconstruction's tuple (or a foreach's left side); Unity's code declares no pointers."""
    ty = n.child_by_field_name('type')
    if ty is not None and ty.type == 'pointer_type':
        return True
    p = n.parent
    if p is not None and p.type == 'argument':
        if text(src, p).lstrip().startswith('out'):
            return False
        # A deconstruction `(int a, (int b, int c)) = ...`: the chain of tuples must end as an assignment's left side. Anything
        # else is tree-sitter reading `new List<(string what, Transform t)> {...}` as `new List < (...) > {...}`.
        child, q = p, p.parent
        while q is not None and q.type in ('tuple_expression', 'argument'):
            child, q = q, q.parent
        if q is not None and q.type == 'assignment_expression':
            left = q.child_by_field_name('left')
            return not (left is not None and left.id == child.id)
        # 16 Nov 2026: a foreach's deconstruction, `foreach ((string id, string back) in list)` (CS0136 slipped by once).
        if q is not None and q.type == 'foreach_statement':
            left = q.child_by_field_name('left')
            return not (left is not None and left.id == child.id)
        return True
    return False


def check(path):
    src = open(path, 'rb').read()
    tree = PARSER.parse(src)
    decls = {}   # scope node id -> list of (name, line, kind)
    nodes = {}   # scope node id -> node

    def add(scope, ident, kind):
        if scope is None or ident is None:
            return
        name = text(src, ident)
        if name == '_' or not name:
            return
        decls.setdefault(scope.id, []).append((name, ident.start_point[0] + 1, kind))
        nodes[scope.id] = scope

    def walk(n):
        t = n.type
        if t == 'parameter' and n.parent is not None and n.parent.type in ('parameter_list', 'bracketed_parameter_list'):
            owner = n.parent.parent
            if owner is not None and owner.type in FUNC:
                add(owner, n.child_by_field_name('name'), 'parameter')
        elif t == 'implicit_parameter' and n.parent is not None and n.parent.type == 'lambda_expression':
            add(n.parent, n, 'parameter')
        elif t == 'variable_declarator':
            vd = n.parent
            owner = vd.parent if vd is not None else None
            if owner is not None:
                if owner.type == 'local_declaration_statement':
                    # tree-sitter reads `required += F(a, b);` as a `required` member's declaration of a tuple (a, b), with an
                    # ERROR inside: a statement the parser could not read declares nothing.
                    scope = None if owner.has_error else stmt_scope(owner)
                elif owner.type in ('for_statement', 'using_statement', 'fixed_statement'):
                    scope = owner
                else:
                    scope = None   # a field, an event: not a local
                nm = n.child_by_field_name('name')
                idents = [nm] if nm is not None else []
                for c in n.named_children:
                    if c.type == 'tuple_pattern':
                        idents += names_in(src, c)
                for i in idents:
                    add(scope, i, 'local')
        elif t == 'foreach_statement':
            left = n.child_by_field_name('left')
            for i in names_in(src, left):
                add(n, i, 'foreach variable')
            if left is not None and left.type == 'declaration_expression':
                pass  # handled as a declaration_expression below
        elif t == 'catch_declaration':
            add(n.parent, n.child_by_field_name('name'), 'catch variable')
        elif t == 'declaration_expression' and not misread_product(src, n):
            nm = n.child_by_field_name('name')
            idents = [nm] if nm is not None else []
            for c in n.named_children:
                if c.type in ('parenthesized_variable_designation', 'tuple_pattern'):
                    idents += names_in(src, c)
            scope = expr_scope(n)
            if n.parent is not None and n.parent.type == 'foreach_statement':
                scope = n.parent
            q = n.parent
            while q is not None and q.type in ('argument', 'tuple_expression'):
                q = q.parent
            if q is not None and q.type == 'foreach_statement':
                scope = q
            for i in idents:
                add(scope, i, 'out/deconstruction variable')
        elif t in ('declaration_pattern', 'recursive_pattern', 'var_pattern'):
            nm = n.child_by_field_name('name')
            idents = [nm] if nm is not None and nm.type == 'identifier' else []
            for c in n.named_children:
                if c.type == 'parenthesized_variable_designation':
                    idents += names_in(src, c)
            if t == 'var_pattern' and not idents:
                for c in n.named_children:
                    if c.type == 'identifier':
                        idents.append(c)
            scope = expr_scope(n)
            for i in idents:
                add(scope, i, 'pattern variable')
        elif t == 'local_function_statement':
            add(stmt_scope(n), n.child_by_field_name('name'), 'local function')
        for c in n.children:
            walk(c)

    walk(tree.root_node)

    hits = []
    for sid, lst in decls.items():
        seen = {}
        for (name, line, kind) in lst:
            if name in seen:
                hits.append((line, f'CS0128 "{name}" ({kind}) declared twice in one scope (first at line {seen[name]})'))
            else:
                seen[name] = line
        # the scopes around this one, up to the function's root
        anc = parent_scope(nodes[sid])
        while anc is not None:
            outer = {nm: ln for (nm, ln, _) in decls.get(anc.id, [])}
            for (name, line, kind) in lst:
                if name in outer:
                    hits.append((line, f'CS0136 "{name}" ({kind}) also declared in an enclosing scope at line {outer[name]}'))
            anc = parent_scope(anc)
    return sorted(set(hits))


def main(paths):
    bad = 0
    for p in paths:
        try:
            hits = check(p)
        except Exception as e:  # never let the tool hide a file
            print(f'{p}: scope2 error {e!r}')
            bad += 1
            continue
        for (line, msg) in hits:
            print(f'{p}({line}): {msg}')
        bad += bool(hits)
    return 1 if bad else 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
