
import re
import psycopg2

from app.config import settings
from psycopg2.extras import RealDictCursor


# --------------------------------------------------
# DATABASE CONNECTION
# --------------------------------------------------

def get_db_connection():
    return psycopg2.connect(
        host=settings.SUPABASE_DB_HOST,
        port=settings.SUPABASE_DB_PORT,
        dbname=settings.SUPABASE_DB_NAME,
        user=settings.SUPABASE_DB_USER,
        password=settings.SUPABASE_DB_PASSWORD,
        sslmode="require",
        connect_timeout=5
    )


def test_connection():
    connection = None

    try:
        connection = get_db_connection()

        with connection.cursor() as cursor:
            cursor.execute("SELECT 1;")
            result = cursor.fetchone()

        return {
            "connected": True,
            "result": result[0]
        }

    except Exception as e:
        return {
            "connected": False,
            "error": str(e)
        }

    finally:
        if connection:
            connection.close()


# --------------------------------------------------
# KEYWORD PROCESSING
# --------------------------------------------------

STOP_WORDS = {
    "where", "can", "i", "buy", "find", "get",
    "the", "a", "an", "in", "at", "is", "are",
    "do", "does", "me", "please", "gcc", "smartmall",
    "want", "would", "could", "like", "looking",
    "for", "some", "any", "of", "to", "my"
}


SYNONYMS = {
    "clothes": ["fashion", "clothing"],
    "cloth": ["fashion"],
    "clothing": ["fashion"],
    "apparel": ["fashion"],
    "dress": ["fashion"],
    "dresses": ["fashion"],

    "shoe": ["footwear"],
    "shoes": ["footwear"],
    "sneakers": ["footwear"],
    "sandals": ["footwear"],

    "foods": ["food"],
    "eat": ["food", "restaurant"],
    "eating": ["food", "restaurant"],
    "restaurants": ["restaurant"],
    "meals": ["food"],

    "drinks": ["beverages"],
    "drink": ["beverages"],
    "tea": ["beverages"],
    "coffee": ["coffee"],

    "groceries": ["grocery"],
    "supermarket": ["grocery"],
    "vegetables": ["grocery"],
    "fruits": ["grocery"],

    "toilet": ["washroom", "restroom"],
    "toilets": ["washroom", "restroom"],
    "bathroom": ["washroom", "restroom"],
    "bathrooms": ["washroom", "restroom"],

    "movies": ["cinema"],
    "movie": ["cinema"],
    "film": ["cinema"],

    "lift": ["elevator"],
    "lifts": ["elevator"],
    "escalator": ["elevators"],
    "parking": ["park"],
    "cars": ["car"],
    "bikes": ["bike"]
}


def extract_keywords(search_term: str):

    words = re.findall(r"[a-zA-Z]+", search_term.lower())

    keywords = []

    for word in words:

        if word in STOP_WORDS:
            continue

        keywords.append(word)

        for synonym in SYNONYMS.get(word, []):
            keywords.append(synonym)

    return list(dict.fromkeys(keywords))


# --------------------------------------------------
# GENERIC DATABASE SEARCH
# --------------------------------------------------

def fetch_matching_records(
    cursor,
    query,
    search_columns,
    keywords,
    order_by="",
    extra_condition=None
):

    if not keywords:
        return []

    conditions = []
    params = []

    for word in keywords:

        for column in search_columns:

            conditions.append(f"{column} ILIKE %s")
            params.append(f"%{word}%")

    where_clause = "(" + " OR ".join(conditions) + ")"

    if extra_condition:
        where_clause = f"({extra_condition}) AND {where_clause}"

    sql = f"{query} WHERE {where_clause} {order_by}"

    cursor.execute(sql, tuple(params))

    column_names = [
        description[0]
        for description in cursor.description
    ]

    return [
        dict(zip(column_names, row))
        for row in cursor.fetchall()
    ]


# --------------------------------------------------
# EXISTING SHOP FUNCTIONS
# --------------------------------------------------

def get_shops():

    connection = None

    try:
        connection = get_db_connection()

        with connection.cursor() as cursor:

            cursor.execute("""
                SELECT
                    s."Name" AS name,
                    s."Description" AS description,
                    s."UnitNumber" AS unit,
                    s."OpenTime" AS open_time,
                    s."CloseTime" AS close_time,
                    f."Name" AS floor,
                    c."Name" AS category,
                    s."MapNodeId" AS map_node_id
                FROM "Shops" s
                LEFT JOIN "Floors" f
                    ON s."FloorId" = f."Id"
                LEFT JOIN "Categories" c
                    ON s."CategoryId" = c."Id"
                ORDER BY s."Id";
            """)

            columns = [
                description[0]
                for description in cursor.description
            ]

            return [
                dict(zip(columns, row))
                for row in cursor.fetchall()
            ]

    except Exception as e:
        print(f"Shop retrieval error: {e}")
        return []

    finally:
        if connection:
            connection.close()


def search_shops(search_term: str):

    data = search_customer_data(search_term)

    return data["shops"]


# --------------------------------------------------
# UNIFIED CUSTOMER DATA RETRIEVAL
# --------------------------------------------------

def search_customer_data(search_term: str):

    connection = None

    keywords = extract_keywords(search_term)

    result = {
        "shops": [],
        "food_dining": [],
        "facilities": [],
        "entertainment": [],
        "promotions": [],
        "parking": {}
    }

    if not keywords:
        return result

    try:

        connection = get_db_connection()

        with connection.cursor() as cursor:

            # 1. SHOPS

            result["shops"] = fetch_matching_records(
                cursor,
                """
                SELECT
                    s."Name" AS name,
                    s."Description" AS description,
                    s."UnitNumber" AS unit,
                    s."OpenTime" AS open_time,
                    s."CloseTime" AS close_time,
                    f."Name" AS floor,
                    c."Name" AS category,
                    s."MapNodeId" AS map_node_id
                FROM "Shops" s
                LEFT JOIN "Floors" f
                    ON s."FloorId" = f."Id"
                LEFT JOIN "Categories" c
                    ON s."CategoryId" = c."Id"
                """,
                [
                    's."Name"',
                    's."Description"',
                    'c."Name"',
                    'c."CategoryType"'
                ],
                keywords,
                'ORDER BY s."Id"'
            )

            # 2. FOOD AND DINING

            result["food_dining"] = fetch_matching_records(
                cursor,
                """
                SELECT
                    fd."Name" AS name,
                    fd."Description" AS description,
                    fd."UnitNumber" AS unit,
                    fd."OpenTime" AS open_time,
                    fd."CloseTime" AS close_time,
                    f."Name" AS floor,
                    c."Name" AS category,
                    fd."MapNodeId" AS map_node_id
                FROM "FoodDining" fd
                LEFT JOIN "Floors" f
                    ON fd."FloorId" = f."Id"
                LEFT JOIN "Categories" c
                    ON fd."CategoryId" = c."Id"
                """,
                [
                    'fd."Name"',
                    'fd."Description"',
                    'c."Name"',
                    'c."CategoryType"'
                ],
                keywords,
                'ORDER BY fd."Id"'
            )

            # 3. MALL FACILITIES

            result["facilities"] = fetch_matching_records(
                cursor,
                """
                SELECT
                    "Name" AS name,
                    "Description" AS description,
                    "LocationText" AS location,
                    "OpenTime" AS open_time,
                    "CloseTime" AS close_time,
                    "MapNodeId" AS map_node_id
                FROM "Facilities"
                """,
                [
                    '"Name"',
                    '"Description"',
                    '"LocationText"'
                ],
                keywords,
                'ORDER BY "Id"'
            )

            # 4. ENTERTAINMENT

            result["entertainment"] = fetch_matching_records(
                cursor,
                """
                SELECT
                    e."Name" AS name,
                    e."Description" AS description,
                    e."UnitNumber" AS unit,
                    e."OpenTime" AS open_time,
                    e."CloseTime" AS close_time,
                    f."Name" AS floor,
                    c."Name" AS category,
                    e."MapNodeId" AS map_node_id
                FROM "Entertainment" e
                LEFT JOIN "Floors" f
                    ON e."FloorId" = f."Id"
                LEFT JOIN "Categories" c
                    ON e."CategoryId" = c."Id"
                """,
                [
                    'e."Name"',
                    'e."Description"',
                    'c."Name"',
                    'c."CategoryType"'
                ],
                keywords,
                'ORDER BY e."Id"'
            )

            # 5. ACTIVE PROMOTIONS

            result["promotions"] = fetch_matching_records(
                cursor,
                """
                SELECT
                    p."Title" AS title,
                    p."Description" AS description,
                    p."StoreName" AS store_name,
                    p."ValidFrom" AS valid_from,
                    p."ValidUntil" AS valid_until,
                    p."MapNodeId" AS map_node_id,
                    c."Name" AS category
                FROM "Promotions" p
                LEFT JOIN "Categories" c
                    ON p."CategoryId" = c."Id"
                """,
                [
                    'p."Title"',
                    'p."Description"',
                    'p."StoreName"',
                    'c."Name"'
                ],
                keywords,
                'ORDER BY p."Id"',
                """
                p."IsActive" = TRUE
                AND (p."ValidFrom" IS NULL OR p."ValidFrom" <= NOW())
                AND (p."ValidUntil" IS NULL OR p."ValidUntil" >= NOW())
                """
            )

            # 6. PARKING INFORMATION

            parking_keywords = {
                "parking", "park", "car", "bike", "van",
                "slot", "slots", "vehicle", "vehicles",
                "rate", "rates", "space", "spaces",
                "available", "occupied"
            }

            if any(word in parking_keywords for word in keywords):

                cursor.execute("""
                    SELECT
                        pf."Name" AS floor,
                        COUNT(ps."Id") AS total_spots,
                        COUNT(ps."Id") FILTER (
                            WHERE ps."Id" IS NOT NULL
                              AND active_session."Id" IS NULL
                        ) AS available_spots,
                        COUNT(ps."Id") FILTER (
                            WHERE ps."Id" IS NOT NULL
                              AND active_session."Id" IS NOT NULL
                        ) AS occupied_spots
                    FROM public."ParkingFloors" pf
                    LEFT JOIN public."ParkingZones" pz
                        ON pz."ParkingFloorId" = pf."Id"
                    LEFT JOIN public."ParkingSlots" ps
                        ON ps."ParkingZoneId" = pz."Id"
                    LEFT JOIN LATERAL (
                        SELECT sess."Id"
                        FROM public."ParkingSessions" sess
                        WHERE sess."ParkingSlotId" = ps."Id"
                          AND sess."ExitTime" IS NULL
                        ORDER BY sess."EntryTime" DESC NULLS LAST
                        LIMIT 1
                    ) active_session ON TRUE
                    GROUP BY pf."Id", pf."Name"
                    ORDER BY pf."Id";
                """)

                result["parking"]["floors"] = [
                    dict(zip(
                        [d[0] for d in cursor.description],
                        row
                    ))
                    for row in cursor.fetchall()
                ]

                cursor.execute("""
                    SELECT
                        pz."Name" AS zone,
                        ps."SlotNumber" AS slot_number,
                        (active_session."Id" IS NOT NULL) AS is_occupied,
                        CASE
                            WHEN active_session."Id" IS NOT NULL
                                THEN 'Occupied'
                            ELSE 'Available'
                        END AS status
                    FROM public."ParkingSlots" ps
                    LEFT JOIN public."ParkingZones" pz
                        ON ps."ParkingZoneId" = pz."Id"
                    LEFT JOIN LATERAL (
                        SELECT sess."Id"
                        FROM public."ParkingSessions" sess
                        WHERE sess."ParkingSlotId" = ps."Id"
                          AND sess."ExitTime" IS NULL
                        ORDER BY sess."EntryTime" DESC NULLS LAST
                        LIMIT 1
                    ) active_session ON TRUE
                    ORDER BY pz."Name", ps."SlotNumber";
                """)

                result["parking"]["slots"] = [
                    dict(zip(
                        [d[0] for d in cursor.description],
                        row
                    ))
                    for row in cursor.fetchall()
                ]

                cursor.execute("""
                    SELECT
                        "RateName" AS rate_name,
                        "HourlyRate" AS hourly_rate,
                        "EffectiveFrom" AS effective_from,
                        "EffectiveTo" AS effective_to
                    FROM public."ParkingRates"
                    WHERE "IsActive" = TRUE
                      AND "EffectiveFrom" <= NOW()
                      AND (
                          "EffectiveTo" IS NULL
                          OR "EffectiveTo" >= NOW()
                      )
                    ORDER BY "Id";
                """)

                result["parking"]["rates"] = [
                    dict(zip(
                        [d[0] for d in cursor.description],
                        row
                    ))
                    for row in cursor.fetchall()
                ]

        return result

    except Exception as e:

        print(f"Customer data retrieval error: {e}")

        return result

    finally:

        if connection:
            connection.close()


def search_food_dining(search_term):
    connection = get_db_connection()

    try:
        cursor = connection.cursor()

        search_pattern = f"%{search_term.strip()}%"

        query = """
            SELECT
                fd."Name" AS name,
                fd."Description" AS description,
                f."Name" AS floor,
                fd."UnitNumber" AS unit,
                c."Name" AS category,
                fd."OpenTime" AS open_time,
                fd."CloseTime" AS close_time,
                fd."HotlineNumber" AS hotline
            FROM public."FoodDining" fd
            LEFT JOIN public."Floors" f
                ON fd."FloorId" = f."Id"
            LEFT JOIN public."Categories" c
                ON fd."CategoryId" = c."Id"
            WHERE
                fd."Name" ILIKE %s
                OR fd."Description" ILIKE %s
                OR c."Name" ILIKE %s
            ORDER BY fd."Name";
        """

        cursor.execute(
            query,
            (search_pattern, search_pattern, search_pattern)
        )

        columns = [column[0] for column in cursor.description]
        results = [
            dict(zip(columns, row))
            for row in cursor.fetchall()
        ]

        return results

    finally:
        cursor.close()
        connection.close()

def search_facilities(search_term):
    connection = get_db_connection()

    try:
        cursor = connection.cursor()

        search_pattern = f"%{search_term.strip()}%"

        query = """
            SELECT
                fa."Name" AS name,
                fa."Description" AS description,
                f."Name" AS floor,
                fa."LocationText" AS location,
                fa."OpenTime" AS open_time,
                fa."CloseTime" AS close_time,
                fa."HotlineNumber" AS hotline
            FROM public."Facilities" fa
            LEFT JOIN public."Floors" f
                ON fa."FloorId" = f."Id"
            WHERE
                fa."Name" ILIKE %s
                OR fa."Description" ILIKE %s
                OR fa."LocationText" ILIKE %s
            ORDER BY fa."Name";
        """

        cursor.execute(
            query,
            (search_pattern, search_pattern, search_pattern)
        )

        columns = [column[0] for column in cursor.description]

        results = [
            dict(zip(columns, row))
            for row in cursor.fetchall()
        ]

        return results

    finally:
        cursor.close()
        connection.close()


def search_promotions(search_term=""):
    connection = get_db_connection()

    try:
        cursor = connection.cursor()

        search_term = (search_term or "").strip()

        # General promotion questions should return
        # all currently active promotions.
        general_terms = {
            "",
            "offer",
            "offers",
            "promotion",
            "promotions",
            "discount",
            "discounts",
            "deal",
            "deals"
        }

        if search_term.lower() in general_terms:
            search_pattern = "%"
        else:
            search_pattern = f"%{search_term}%"

        query = """
            SELECT
                p."Title" AS title,
                p."Description" AS description,
                TRIM(p."StoreName") AS store_name,
                p."ValidFrom" AS valid_from,
                p."ValidUntil" AS valid_until
            FROM public."Promotions" p
            WHERE
                p."IsActive" IS TRUE
                AND p."ValidFrom" <= NOW()
                AND p."ValidUntil" >= NOW()
                AND (
                    p."Title" ILIKE %s
                    OR p."Description" ILIKE %s
                    OR p."StoreName" ILIKE %s
                )
            ORDER BY p."ValidUntil" ASC;
        """

        cursor.execute(
            query,
            (search_pattern, search_pattern, search_pattern)
        )

        columns = [column[0] for column in cursor.description]

        results = [
            dict(zip(columns, row))
            for row in cursor.fetchall()
        ]

        return results

    finally:
        cursor.close()
        connection.close()
        


def search_entertainment(search_term=""):
    connection = get_db_connection()

    try:
        cursor = connection.cursor()

        search_pattern = f"%{search_term.strip()}%"

        query = """
            
SELECT
    e."Name" AS name,
    e."Description" AS description,
    f."Name" AS floor,
    e."UnitNumber" AS unit,
    c."Name" AS category,
    e."OpenTime" AS open_time,
    e."CloseTime" AS close_time
FROM public."Entertainment" e
LEFT JOIN public."Floors" f
    ON e."FloorId" = f."Id"
LEFT JOIN public."Categories" c
    ON e."CategoryId" = c."Id"
WHERE
    e."Name" ILIKE %s
    OR e."Description" ILIKE %s
    OR c."Name" ILIKE %s
ORDER BY e."Name";

        """

        cursor.execute(
            query,
            (search_pattern, search_pattern, search_pattern)
        )

        columns = [column[0] for column in cursor.description]

        return [
            dict(zip(columns, row))
            for row in cursor.fetchall()
        ]

    finally:
        cursor.close()
        connection.close()

from psycopg2.extras import RealDictCursor

def search_parking_availability():
    conn = get_db_connection()

    try:
        with conn.cursor(cursor_factory=RealDictCursor) as cursor:
            cursor.execute("""
                SELECT
                    pf."Name" AS floor,
                    COUNT(ps."Id") AS total_spots,
                    COUNT(ps."Id") FILTER (
                        WHERE ps."Id" IS NOT NULL
                          AND active_session."Id" IS NULL
                    ) AS available_spots,
                    COUNT(ps."Id") FILTER (
                        WHERE ps."Id" IS NOT NULL
                          AND active_session."Id" IS NOT NULL
                    ) AS occupied_spots
                FROM public."ParkingFloors" pf
                LEFT JOIN public."ParkingZones" pz
                    ON pz."ParkingFloorId" = pf."Id"
                LEFT JOIN public."ParkingSlots" ps
                    ON ps."ParkingZoneId" = pz."Id"
                LEFT JOIN LATERAL (
                    SELECT sess."Id"
                    FROM public."ParkingSessions" sess
                    WHERE sess."ParkingSlotId" = ps."Id"
                      AND sess."ExitTime" IS NULL
                    ORDER BY sess."EntryTime" DESC NULLS LAST
                    LIMIT 1
                ) active_session ON TRUE
                GROUP BY pf."Id", pf."Name"
                ORDER BY pf."Id";
            """)

            return cursor.fetchall()

    finally:
        conn.close()

def search_parking_rates():
    conn = get_db_connection()
    try:
        with conn.cursor(cursor_factory=RealDictCursor) as cursor:
            cursor.execute("""
                SELECT
                    "RateName" AS rate_name,
                    "HourlyRate" AS hourly_rate,
                    "EffectiveFrom" AS effective_from,
                    "EffectiveTo" AS effective_to
                FROM public."ParkingRates"
                WHERE "IsActive" = TRUE
                  AND "EffectiveFrom" <= NOW()
                  AND (
                      "EffectiveTo" IS NULL
                      OR "EffectiveTo" >= NOW()
                  )
                ORDER BY "Id";
            """)
            return cursor.fetchall()
    finally:
        conn.close()

def search_parking_zones():
    conn = get_db_connection()

    try:
        with conn.cursor(cursor_factory=RealDictCursor) as cursor:
            cursor.execute("""
                SELECT
                    z."Name" AS zone_name,
                    pf."Name" AS parking_floor
                FROM public."ParkingZones" z
                LEFT JOIN public."ParkingFloors" pf
                    ON z."ParkingFloorId" = pf."Id"
                ORDER BY z."Name";
            """)

            return cursor.fetchall()

    finally:
        conn.close()

def search_parking_slots():
    conn = get_db_connection()

    try:
        with conn.cursor(cursor_factory=RealDictCursor) as cursor:
            cursor.execute("""
                SELECT
                    ps."SlotNumber" AS slot_number,
                    (active_session."Id" IS NOT NULL) AS is_occupied,
                    CASE
                        WHEN active_session."Id" IS NOT NULL
                            THEN 'Occupied'
                        ELSE 'Available'
                    END AS status,
                    pz."Name" AS zone_name,
                    pf."Name" AS parking_floor
                FROM public."ParkingSlots" ps
                LEFT JOIN public."ParkingZones" pz
                    ON ps."ParkingZoneId" = pz."Id"
                LEFT JOIN public."ParkingFloors" pf
                    ON pz."ParkingFloorId" = pf."Id"
                LEFT JOIN LATERAL (
                    SELECT sess."Id"
                    FROM public."ParkingSessions" sess
                    WHERE sess."ParkingSlotId" = ps."Id"
                      AND sess."ExitTime" IS NULL
                    ORDER BY sess."EntryTime" DESC NULLS LAST
                    LIMIT 1
                ) active_session ON TRUE
                ORDER BY pz."Name", ps."SlotNumber";
            """)

            return cursor.fetchall()

    finally:
        conn.close()
