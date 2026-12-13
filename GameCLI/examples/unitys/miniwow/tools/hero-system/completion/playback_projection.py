"""Original field projection shared by the formal MW-070 workbook author.

These functions do not write workbooks or generated configuration. Existing legacy
columns remain owned by the existing source author; new columns retain arrays.
"""


def play_fields(row):
    animations = row["Animations"]
    particles = row["Particles"]
    hide = row["HideModel"]
    return {
        "AnimationClips": [item["Name"] for item in animations],
        "AnimationDurations": [item["Time"] for item in animations],
        "CastParticleKeys": [item["Name"] for item in particles],
        "CastDelays": [item["Delay"] for item in particles],
        "CastX": [item["Offset"]["X"] for item in particles],
        "CastY": [item["Offset"]["Y"] for item in particles],
        "CastZ": [item["Offset"]["Z"] for item in particles],
        "HideDelay": hide["Delay"] if hide else 0,
        "HideDuration": hide["Duration"] if hide else 0,
        "SoundKeys": [item["Name"] for item in row["Sounds"]],
        "SoundVolumes": [item["Volume"] for item in row["Sounds"]],
        "SoundDelays": [item["Delay"] for item in row["Sounds"]],
    }


def projectile_kind(row):
    return {"Zombie.Table.Play.NormalBulletParam": 0,
            "Zombie.Table.Play.CurveBulletParam": 1,
            "Zombie.Table.Play.ScatteredBulletParam": 2,
            "Zombie.Table.Play.LightningBulletParam": 3}[row["BulletParam"]["$type"]]


def projectile_fields(row):
    return {"EjectTime": row["BulletParam"].get("EjectTime", 0)}


def hero_speed(level_rows, hero):
    values = {next(item["AttributeValue"] for item in row["Attribute"]
                   if item["AttributeID"] == 4110)
              for row in level_rows if row["ID"] // 1000 == hero["LevelGroup"]}
    assert len(values) == 1, (hero["ID"], values)
    return values.pop()


def monster_speed(row, attributes):
    values = [item["Min"] for item in row["BaseAttributeRange"]
              if attributes[item["AttributeID"]]["AttributeType"]["value"] == 8]
    assert len(values) <= 1, (row["ID"], values)
    return values[0] if values else 0
