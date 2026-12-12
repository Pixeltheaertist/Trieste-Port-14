## Survivor

roles-antag-survivor-name = Survivor
# It's a Halo reference
roles-antag-survivor-objective = Current Objective: Survive

survivor-role-greeting =
    You are a Survivor.
    Above all you need to make it back to SolGov alive.
    Collect as much firepower as needed to guarantee your survival.
    Trust no one.

survivor-round-end-dead-count =
{
    $deadCount ->
        [one] [color=red]{$deadCount}[/color] survivor died.
        *[other] [color=red]{$deadCount}[/color] survivors died.
}

survivor-round-end-alive-count =
{
    $aliveCount ->
        [one] [color=yellow]{$aliveCount}[/color] survivor was marooned on the station.
        *[other] [color=yellow]{$aliveCount}[/color] survivors were marooned on the station.
}

survivor-round-end-alive-on-shuttle-count =
{
    $aliveCount ->
        [one] [color=green]{$aliveCount}[/color] survivor made it out alive.
        *[other] [color=green]{$aliveCount}[/color] survivors made it out alive.
}

## Wizard

objective-issuer-swf = [color=turquoise]The Space Wizards Federation[/color]

wizard-title = Wizard
wizard-description = There's a wizard on the platform! You never know what they might do.

roles-antag-wizard-name = Wizard
roles-antag-wizard-objective = Use your mastery of the arcane to sow chaos and discord.

wizard-role-greeting =
    It's wizard time!
    The Space Wizards Federation and SolGov are in alliance. You've been selected to pay a visit to Trieste Port, an ex-NT oilrig backed by them.
    Show Trieste-Port a mngical time! We could use their funding for more magic, spells, and table-top game nights.

wizard-round-end-name = wizard

## TODO: Wizard Apprentice (Coming sometime post-wizard release)
