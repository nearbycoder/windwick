# Unity 6000.3 logs a program count for each serialized shader and graphics API.
BEGIN {
    count = split("Beam Coast Glow Grass Sea Sky", names)
}
/Shader error in 'Windwick\// { print; failed = 1 }
/^Serialized binary data for shader / { shader = $6 }
shader ~ /^Windwick\// && /total internal programs:/ {
    backends[$1] = 1
    programs[shader, $1] = $5 + 0
}
END {
    if (!length(backends)) {
        print "No Windwick shader programs found in " FILENAME
        exit 1
    }
    for (api in backends) {
        for (i = 1; i <= count; i++) {
            shader = "Windwick/" names[i]
            if (!programs[shader, api]) {
                print "Missing shader programs for " shader " on " api
                failed = 1
            }
        }
    }
    exit failed
}
