import json
import math

# Center of Medina (Zitouna Mosque)
ORIGIN_LAT = 36.7983
ORIGIN_LON = 10.1714
EARTH_RADIUS = 6378137.0

def meters_to_latlon(dx, dz):
    lat = ORIGIN_LAT + (dz / EARTH_RADIUS) * (180.0 / math.pi)
    lon = ORIGIN_LON + (dx / (EARTH_RADIUS * math.cos(ORIGIN_LAT * math.pi / 180.0))) * (180.0 / math.pi)
    return round(lat, 7), round(lon, 7)

def make_way(way_id, pts, tags):
    geom = []
    for x, z in pts:
        lat, lon = meters_to_latlon(x, z)
        geom.append({"lat": lat, "lon": lon})
    return {
        "type": "way",
        "id": way_id,
        "tags": tags,
        "geometry": geom
    }

elements = []
way_id = 1000

# 1. Great Mosque of Ez-Zitouna (Central Grand Mosque)
# Dimensions approx 75m x 60m
zitouna_pts = [
    (-35, -30),
    (35, -30),
    (35, 30),
    (-35, 30),
    (-35, -30)
]
elements.append(make_way(way_id, zitouna_pts, {
    "building": "mosque",
    "name": "Mosquée Al-Zaytuna",
    "building:levels": "3",
    "height": "12m"
}))
way_id += 1

# Minaret of Zitouna (distinct tall square tower on NW corner)
minaret_pts = [
    (-38, 22),
    (-30, 22),
    (-30, 30),
    (-38, 30),
    (-38, 22)
]
elements.append(make_way(way_id, minaret_pts, {
    "building": "tower",
    "name": "Minaret Ez-Zitouna",
    "height": "44m"
}))
way_id += 1

# 2. Main Streets & Souks (Highways)
# Rue Jemaa Zitouna (East toward Bab Bhar)
elements.append(make_way(way_id, [
    (38, 0), (70, 2), (110, -2), (160, 3), (210, 0)
], {"highway": "pedestrian", "name": "Rue Jemaa Zitouna"}))
way_id += 1

# Souk el Attarine (North of Mosque)
elements.append(make_way(way_id, [
    (-40, 34), (0, 34), (40, 34)
], {"highway": "pedestrian", "name": "Souk el Attarine"}))
way_id += 1

# Rue Sidi Ben Arous (Northbound main spine)
elements.append(make_way(way_id, [
    (-40, 34), (-42, 70), (-40, 110), (-38, 150), (-40, 190)
], {"highway": "living_street", "name": "Rue Sidi Ben Arous"}))
way_id += 1

# Souk des Étoffes (West of Mosque)
elements.append(make_way(way_id, [
    (-40, 34), (-40, 0), (-40, -34)
], {"highway": "pedestrian", "name": "Souk des Étoffes"}))
way_id += 1

# Souk des Femmes (South of Mosque)
elements.append(make_way(way_id, [
    (-40, -34), (0, -34), (40, -34)
], {"highway": "pedestrian", "name": "Souk des Femmes"}))
way_id += 1

# Rue Tourbet el Bey (Southbound main spine)
elements.append(make_way(way_id, [
    (-40, -34), (-42, -70), (-45, -110), (-42, -150), (-40, -190)
], {"highway": "living_street", "name": "Rue Tourbet el Bey"}))
way_id += 1

# Souk el Trouk (Alley east of Attarine)
elements.append(make_way(way_id, [
    (40, 34), (42, 70), (45, 110), (42, 150)
], {"highway": "footway", "name": "Souk el Trouk"}))
way_id += 1

# Connecting Souk Chechias
elements.append(make_way(way_id, [
    (-42, 70), (0, 70), (42, 70)
], {"highway": "pedestrian", "name": "Souk des Chéchias"}))
way_id += 1

# Connecting Cross Alley North
elements.append(make_way(way_id, [
    (-40, 110), (0, 112), (45, 110)
], {"highway": "footway", "name": "Rue de la Kasbah Cross"}))
way_id += 1

# Connecting Alley East 1
elements.append(make_way(way_id, [
    (40, -34), (40, 0), (40, 34)
], {"highway": "footway", "name": "Souk el Belghadjiya"}))
way_id += 1

# Connecting Alley South
elements.append(make_way(way_id, [
    (-42, -70), (0, -72), (45, -70)
], {"highway": "footway", "name": "Impasse du Mufti"}))
way_id += 1

# 3. Dense Medina Building Blocks (Souks, Dars, Madrasas, Palaces)
# Traditional Medina blocks line the streets, separated by narrow alleys
building_blocks = [
    # North of Souk Attarine (between Sidi Ben Arous and Souk el Trouk)
    [(-36, 38), (-4, 38), (-4, 66), (-36, 66)],
    [(4, 38), (36, 38), (36, 66), (4, 66)],
    
    # West of Sidi Ben Arous (North)
    [(-85, 38), (-46, 38), (-46, 66), (-85, 66)],
    [(-85, 74), (-46, 74), (-46, 106), (-85, 106)],
    [(-85, 114), (-44, 114), (-44, 146), (-85, 146)],
    [(-85, 154), (-44, 154), (-44, 186), (-85, 186)],
    
    # Between Sidi Ben Arous and Trouk (Upper North)
    [(-36, 74), (-4, 74), (-4, 106), (-36, 106)],
    [(4, 74), (38, 74), (38, 106), (4, 106)],
    [(-36, 116), (-4, 116), (-4, 146), (-36, 146)],
    [(4, 116), (38, 116), (38, 146), (4, 146)],
    [(-36, 154), (0, 154), (0, 186), (-36, 186)],
    [(4, 154), (40, 154), (40, 186), (4, 186)],

    # East of Trouk (North-East quadrant)
    [(48, 38), (85, 38), (85, 66), (48, 66)],
    [(48, 74), (85, 74), (85, 106), (48, 106)],
    [(50, 114), (85, 114), (85, 146), (50, 146)],
    
    # West of Mosque (West of Souk des Etoffes)
    [(-85, -30), (-46, -30), (-46, 30), (-85, 30)],
    
    # South-West of Mosque (West of Tourbet el Bey)
    [(-85, -66), (-46, -66), (-46, -38), (-85, -38)],
    [(-85, -106), (-48, -106), (-48, -74), (-85, -74)],
    [(-85, -146), (-46, -146), (-46, -114), (-85, -114)],
    [(-85, -186), (-44, -186), (-44, -154), (-85, -154)],
    
    # South of Mosque (East of Tourbet el Bey)
    [(-36, -66), (-4, -66), (-4, -38), (-36, -38)],
    [(4, -66), (36, -66), (36, -38), (4, -38)],
    [(-36, -106), (-4, -106), (-4, -74), (-36, -74)],
    [(4, -106), (36, -106), (36, -74), (4, -74)],
    [(-36, -146), (-4, -146), (-4, -114), (-36, -114)],
    [(4, -146), (36, -146), (36, -114), (4, -114)],
    [(-36, -186), (0, -186), (0, -154), (-36, -154)],
    [(4, -186), (40, -186), (40, -154), (4, -154)],
    
    # East of Mosque (Rue Jemaa Zitouna corridor - North side)
    [(44, 6), (70, 6), (70, 30), (44, 30)],
    [(76, 6), (106, 6), (106, 30), (76, 30)],
    [(112, 6), (150, 6), (150, 30), (112, 30)],
    [(156, 6), (200, 6), (200, 30), (156, 30)],
    
    # East of Mosque (Rue Jemaa Zitouna corridor - South side)
    [(44, -30), (70, -30), (70, -6), (44, -6)],
    [(76, -30), (106, -30), (106, -6), (76, -6)],
    [(112, -30), (150, -30), (150, -6), (112, -6)],
    [(156, -30), (200, -30), (200, -6), (156, -6)],
]

names = [
    "Dar Lasram", "Madrasa Slimaniya", "Dar Ben Abdallah", "Zaouia Sidi Brahim",
    "Dar El Bey", "Tourbet El Bey", "Souk des Orfèvres", "Madrasa Mouradiyya",
    "Dar Chahed", "Café El M'rabet", "Fondouk El Attarine", "Dar Othman",
    "Palais Ksar Said", "Dar Bach Hamba", "Bibliothèque Khaldounia", "Zaouia Sidi Ben Arous"
]

for i, poly in enumerate(building_blocks):
    pts = list(poly)
    pts.append(pts[0]) # close polygon
    tag_name = names[i % len(names)] if i < len(names) else f"Dar_{i+1}"
    levels = 2 if (i % 3 != 0) else 3
    elements.append(make_way(way_id, pts, {
        "building": "yes",
        "name": tag_name,
        "building:levels": str(levels)
    }))
    way_id += 1

osm_data = {
    "version": 0.6,
    "generator": "Overpass API",
    "elements": elements
}

with open("c:/Users/azizd/GTA/Assets/medina.json", "w", encoding="utf-8") as f:
    json.dump(osm_data, f, indent=2)

print(f"Generated {len(elements)} elements into Assets/medina.json")
