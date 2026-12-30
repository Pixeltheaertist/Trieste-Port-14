using Content.Shared.Access;
using Robust.Shared.Prototypes;

namespace Content.Shared._TP.Access;

[Prototype]
public sealed partial class DepartmentJobsPrototype : IPrototype
{
        [ViewVariables]
        [IdDataField]
        public string ID { get; private set; } = default!;

        /// <summary>
        ///     The player-visible name of the department.
        /// </summary>
        [DataField]
        public string? Name { get; set; }

        /// <summary>
        ///     The jobs that belong to this department.
        /// </summary>
        [DataField]
        public ProtoId<AccessLevelPrototype>[]? Jobs { get; set; }
}
