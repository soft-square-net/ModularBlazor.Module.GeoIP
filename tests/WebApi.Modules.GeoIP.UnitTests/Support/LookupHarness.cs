using System.Linq.Expressions;
using System.Reflection;
using soft.square.net.WebApi.Contracts.Lookups;

namespace soft.square.net.WebApi.Modules.GeoIP.UnitTests.Support;

/// <summary>
/// Runs a module's <see cref="ILookupModule"/> without the platform host (its lookup engine, <c>LookupSet</c> and
/// <c>LookupDefinition</c>, is internal to the WebApi, not a package). It records each definition, checks it the way the
/// host does when it installs the module (a valid name, properties that exist, a key and a text, a declared permission),
/// and searches it with the expressions the host builds: a fixed source, <c>x.Field != null &amp;&amp;
/// x.Field.ToLower().Contains(q.ToLowerInvariant())</c> over the SearchOn fields (or the text) joined with OR, the
/// culture's text, order by the text then the key, <c>Skip</c> / <c>Take(take + 1)</c>. The queries go through the
/// source's own <see cref="IQueryProvider"/>, so an in-memory source runs them with LINQ to Objects, as the host does
/// when the provider is not EF Core's.
/// </summary>
public sealed class LookupHarness : ILookupBuilder
{
    private readonly Dictionary<string, IDefinition> _lookups = new(StringComparer.Ordinal);

    public LookupHarness(ILookupModule module, IEnumerable<string> declaredPermissions)
    {
        module.Register(this);
        var permissions = declaredPermissions.ToHashSet(StringComparer.Ordinal);
        foreach (var (name, lookup) in _lookups) lookup.Check(name, permissions);
    }

    public IReadOnlyCollection<string> Names => _lookups.Keys;

    public ILookupDefinitionBuilder<T> For<T>(string name) where T : class
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(name, "^[a-z0-9-]+$")) throw new ArgumentException($"Bad lookup name '{name}'.");
        if (_lookups.ContainsKey(name)) throw new ArgumentException($"Lookup '{name}' is registered twice.");
        var definition = new Definition<T>();
        _lookups[name] = definition;
        return definition;
    }

    public Definition<T> Get<T>(string name) where T : class => (Definition<T>)_lookups[name];

    private interface IDefinition
    {
        void Check(string name, IReadOnlySet<string> permissions);
    }

    public sealed class Definition<T> : ILookupDefinitionBuilder<T>, IDefinition where T : class
    {
        private readonly Dictionary<string, LambdaExpression> _texts = new(StringComparer.Ordinal);
        private readonly List<string> _searchOn = [];
        private readonly List<string> _properties = [];

        public LambdaExpression? KeyExpression { get; private set; }
        public LambdaExpression? TextExpression { get; private set; }
        public string? RequiredPermission { get; private set; }
        public string? LabelText { get; private set; }
        public IReadOnlyList<string> SearchFields => _searchOn;
        public List<string> ColumnNames { get; } = [];
        public string? ParentProperty { get; private set; }
        public Func<IServiceProvider, IQueryable<T>>? SourceFactory { get; private set; }

        public ILookupDefinitionBuilder<T> Key<TKey>(Expression<Func<T, TKey>> key) { KeyExpression = key; return this; }
        public ILookupDefinitionBuilder<T> Text(Expression<Func<T, string>> text) { TextExpression = text; return this; }
        public ILookupDefinitionBuilder<T> Text(string culture, Expression<Func<T, string>> text) { _texts[culture] = text; return this; }
        public ILookupDefinitionBuilder<T> TextField(string property) { _properties.Add(property); return this; }
        public ILookupDefinitionBuilder<T> Render(Func<LookupItem, string> render) => this;
        public ILookupDefinitionBuilder<T> SearchOn(params string[] properties) { _searchOn.AddRange(properties); _properties.AddRange(properties); return this; }
        public ILookupDefinitionBuilder<T> Where(Expression<Func<T, bool>> predicate) => throw new NotSupportedException("Not used by the GeoIP lookups.");
        public ILookupDefinitionBuilder<T> OrderBy<TValue>(Expression<Func<T, TValue>> order, bool descending = false) => throw new NotSupportedException("Not used by the GeoIP lookups.");
        public ILookupDefinitionBuilder<T> ParentField(string property) { ParentProperty = property; _properties.Add(property); return this; }
        public ILookupDefinitionBuilder<T> Hierarchy(string parentProperty, string? leafProperty = null) { ParentProperty = parentProperty; _properties.Add(parentProperty); return this; }
        public ILookupDefinitionBuilder<T> FilterOn(string property, string? label = null, string? valueLookup = null) { _properties.Add(property); return this; }
        public ILookupDefinitionBuilder<T> Columns(params string[] properties) { ColumnNames.AddRange(properties); _properties.AddRange(properties); return this; }
        public ILookupDefinitionBuilder<T> Permission(string permission) { RequiredPermission = permission; return this; }
        public ILookupDefinitionBuilder<T> Label(string label, string? description = null) { LabelText = label; return this; }
        public ILookupDefinitionBuilder<T> Source(Func<IServiceProvider, IQueryable<T>> source) { SourceFactory = source; return this; }
        public ILookupDefinitionBuilder<T> FieldLabel(string property, string culture, string label) => this;
        public ILookupDefinitionBuilder<T> ColumnDisplay(string property, string display) => this;

        void IDefinition.Check(string name, IReadOnlySet<string> permissions)
        {
            foreach (var property in _properties) Property(property);
            foreach (var field in _searchOn)
                if (Property(field).PropertyType != typeof(string)) throw new ArgumentException($"Search field '{field}' must be a string property.");
            if (KeyExpression is null) throw new ArgumentException($"Lookup '{name}' has no key.");
            if (TextExpression is null) throw new ArgumentException($"Lookup '{name}' has no text.");
            if (SourceFactory is null) throw new ArgumentException($"Lookup '{name}' has no source (the host would use the module's DbContext, which GeoIP has none of).");
            if (RequiredPermission is { } p && !permissions.Contains(p))
                throw new ArgumentException($"Lookup '{name}' requires '{p}', which is not declared in the manifest.");
        }

        /// <summary>A search as <c>GET /api/{prefix}/lookups/{name}?q=&amp;skip=&amp;take=</c> runs it, in <paramref name="culture"/>'s text.</summary>
        public LookupPage Search(string? q, string culture = "ar", int skip = 0, int take = 20, bool includeTotal = false)
        {
            var source = SourceFactory!(EmptyServices.Instance);
            var x = Expression.Parameter(typeof(T), "x");
            var text = Rebind(_texts.GetValueOrDefault(culture) ?? TextExpression!, x);
            var filtered = source;
            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = Expression.Constant(q.Trim().ToLowerInvariant());
                var targets = _searchOn.Count == 0 ? new List<Expression> { text } : _searchOn.Select(f => (Expression)Expression.Property(x, f)).ToList();
                var any = targets.Select(t => Like(t, term)).Aggregate(Expression.OrElse);
                filtered = filtered.Where(Expression.Lambda<Func<T, bool>>(any, x));
            }
            var total = includeTotal ? filtered.Count() : (int?)null;
            var key = Rebind(KeyExpression!, x);
            var ordered = filtered.OrderBy(Expression.Lambda<Func<T, string>>(text, x)).ThenBy(Expression.Lambda<Func<T, string>>(Expression.Call(key, nameof(ToString), Type.EmptyTypes), x));
            var rows = ordered.Skip(skip).Take(take + 1)
                .Select(Expression.Lambda<Func<T, LookupItem>>(
                    Expression.New(typeof(LookupItem).GetConstructor([typeof(string), typeof(string)])!, Expression.Call(Expression.Convert(key, typeof(object)), nameof(ToString), Type.EmptyTypes), text), x))
                .ToList();
            return new LookupPage([.. rows.Take(take)], rows.Count > take, total);
        }

        /// <summary>The items with these keys, as <c>/keys</c> resolves them (missing keys are absent).</summary>
        public IReadOnlyList<LookupItem> Resolve(IEnumerable<string> keys, string culture = "ar")
        {
            var wanted = keys.ToHashSet(StringComparer.Ordinal);
            return [.. Search(null, culture, take: 1000).Items.Where(i => wanted.Contains(i.Key))];
        }

        /// <summary><c>member != null &amp;&amp; member.ToLower().Contains(term)</c>, like the host's engine.</summary>
        private static Expression Like(Expression member, Expression loweredTerm) =>
            Expression.AndAlso(
                Expression.NotEqual(member, Expression.Constant(null, typeof(string))),
                Expression.Call(Expression.Call(member, typeof(string).GetMethod(nameof(string.ToLower), Type.EmptyTypes)!),
                    typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!, loweredTerm));

        private static PropertyInfo Property(string name) =>
            typeof(T).GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase) is { } p && (p.PropertyType.IsValueType || p.PropertyType == typeof(string))
                ? p
                : throw new ArgumentException($"'{name}' is not a scalar property of {typeof(T).Name}.");

        private static Expression Rebind(LambdaExpression lambda, ParameterExpression x) => new Swap(lambda.Parameters[0], x).Visit(lambda.Body);
    }

    private sealed class Swap(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : base.VisitParameter(node);
    }

    private sealed class EmptyServices : IServiceProvider
    {
        public static EmptyServices Instance { get; } = new();
        public object? GetService(Type serviceType) => null;
    }
}
