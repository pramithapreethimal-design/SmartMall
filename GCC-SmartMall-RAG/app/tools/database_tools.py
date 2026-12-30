
from langchain_core.tools import tool

from app.services.supabase_service import search_shops as db_search_shops
from app.services.supabase_service import (
    search_food_dining as db_search_food_dining
)
from app.services.supabase_service import (
    search_facilities as db_search_facilities
)
from app.services.supabase_service import (
    search_promotions as db_search_promotions
)
from app.services.supabase_service import (
    search_entertainment as db_search_entertainment
)
from app.services.supabase_service import (
    search_parking_availability as db_search_parking_availability,
    search_parking_rates as db_search_parking_rates,
    search_parking_slots as db_search_parking_slots
)


@tool
def search_shops(query: str) -> str:
    """
    Search GCC SmartMall shops using PostgreSQL.

    Use this tool when customers ask about:
    - Shops and stores
    - Products sold by shops
    - Shop locations
    - Floors and unit numbers
    - Shop opening and closing times
    """

    shops = db_search_shops(query)

    if not shops:
        return "No matching shop information was found in PostgreSQL."

    results = []

    for shop in shops:
        results.append(
            f"""
Shop: {shop.get('name', 'Unknown')}
Description: {shop.get('description', 'Not available')}
Floor: {shop.get('floor', 'Not available')}
Unit: {shop.get('unit', 'Not available')}
Category: {shop.get('category', 'Not available')}
Opening Time: {shop.get('open_time', 'Not available')}
Closing Time: {shop.get('close_time', 'Not available')}
"""
        )

    return "\n".join(results)


@tool
def search_food_dining(query: str) -> str:
    """
    Search GCC SmartMall restaurants, cafes, food outlets,
    beverages and grocery stores.

    Use for questions about:
    - Restaurants and fast food
    - Coffee, tea and beverages
    - Food and drinks
    - Grocery stores
    - Dining locations, floors and unit numbers
    - Food outlet opening hours
    """

    outlets = db_search_food_dining(query)

    if not outlets:
        return "No matching food or dining information was found."

    results = []

    for outlet in outlets:
        results.append(
            f"""
Outlet: {outlet.get('name', 'Unknown')}
Description: {outlet.get('description', 'Not available')}
Floor: {outlet.get('floor', 'Not available')}
Unit: {outlet.get('unit', 'Not available')}
Category: {outlet.get('category', 'Not available')}
Opening Time: {outlet.get('open_time', 'Not available')}
Closing Time: {outlet.get('close_time', 'Not available')}
"""
        )

    return "\n".join(results)


@tool
def search_facilities(query: str) -> str:
    """
    Search GCC SmartMall customer facilities.

    Use this tool for questions about:
    - ATMs and cash machines
    - Washrooms and restrooms
    - Information desk
    - First aid
    - Wheelchair accessibility
    - Elevators and escalators
    - Facility locations
    """

    facilities = db_search_facilities(query)

    if not facilities:
        return "No matching facility information was found."

    results = []

    for facility in facilities:
        results.append(
            f"""
Facility: {facility.get('name', 'Unknown')}
Description: {facility.get('description') or 'Not available'}
Floor: {facility.get('floor') or 'Not specified'}
Location: {facility.get('location') or 'Not specified'}
Opening Time: {facility.get('open_time') or 'Not available'}
Closing Time: {facility.get('close_time') or 'Not available'}
Hotline: {facility.get('hotline') or 'Not available'}
"""
        )

    return "\n".join(results)


@tool
def search_promotions(query: str) -> str:
    """
    Search currently active GCC SmartMall promotions.

    Use this tool for questions about:
    - Current promotions and discounts
    - Store-specific offers
    - Credit card offers
    - Discount percentages
    - Promotion conditions and validity
    """

    promotions = db_search_promotions(query)

    if not promotions:
        return "No currently active promotions were found."

    results = []

    for promotion in promotions:
        store_name = (
            promotion.get("store_name") or "Unknown"
        ).strip()

        valid_from = promotion.get("valid_from")
        valid_until = promotion.get("valid_until")

        results.append(
            f"""
Promotion: {promotion.get('title', 'Not available')}
Store: {store_name}
Description: {promotion.get('description', 'Not available')}
Valid From: {valid_from}
Valid Until: {valid_until}
"""
        )

    return "\n".join(results)


@tool
def search_entertainment(query: str) -> str:
    """
    Search GCC SmartMall entertainment facilities.

    Use this tool for questions about:
    - Cinema
    - Entertainment options
    - Entertainment locations
    - Cinema floor and unit information
    """

    entertainment_items = db_search_entertainment(query)

    if not entertainment_items:
        return "No matching entertainment information was found."

    results = []

    for item in entertainment_items:
        description = item.get("description")
        open_time = item.get("open_time")
        close_time = item.get("close_time")

        # Ignore placeholder values such as "1"
        if description == "1":
            description = None

        if open_time == "1":
            open_time = None

        if close_time == "1":
            close_time = None

        results.append(
            f"""
Entertainment: {item.get('name', 'Unknown')}
Category: {item.get('category') or 'Not available'}
Floor: {item.get('floor') or 'Not available'}
Unit: {item.get('unit') or 'Not available'}
Description: {description or 'Not available'}
Opening Time: {open_time or 'Not available'}
Closing Time: {close_time or 'Not available'}
"""
        )

    return "\n".join(results)


@tool
def search_parking_availability(query: str = "") -> str:
    """
    Search overall parking availability by floor.

    Use for questions about:
    - Available parking spaces
    - Total parking capacity
    - Occupied parking spaces
    - Parking availability by floor
    """

    results = db_search_parking_availability()

    if not results:
        return "No parking availability information found."

    formatted_results = []

    for row in results:
        formatted_results.append(
            f"""
Floor: {row.get('floor', 'Unknown')}
Total spots: {row.get('total_spots', 0)}
Available spots: {row.get('available_spots', 0)}
Occupied spots: {row.get('occupied_spots', 0)}
"""
        )

    return "\n".join(formatted_results)


@tool
def search_parking_rates(vehicle_type: str = "") -> str:
    """
    Search hourly parking rates.

    Use for questions about:
    - Parking fees
    - Hourly parking rates
    - Car parking rates
    - Motorcycle parking rates
    - Standard and VIP parking rates
    """

    results = db_search_parking_rates()

    if vehicle_type:
        results = [
            row for row in results
            if vehicle_type.lower() in (
                row.get("rate_name") or ""
            ).lower()
        ]

    if not results:
        return "No parking rate information found."

    formatted_results = []

    for row in results:
        formatted_results.append(
            f"""
Rate name: {row.get('rate_name', 'Not available')}
Hourly rate: Rs. {row.get('hourly_rate', 'Not available')}
Effective from: {row.get('effective_from', 'Not available')}
Effective until: {row.get('effective_to') or 'No expiry date'}
"""
        )

    return "\n".join(formatted_results)


@tool
def search_parking_slots(query: str = "") -> str:
    """
    Search individual parking slots and their status.

    Use for questions about:
    - Specific parking slots
    - Parking zones
    - Occupied parking spaces
    - Available parking spaces
    - Parking slot locations
    """

    results = db_search_parking_slots()

    if query:
        query_lower = query.lower()

        results = [
            row for row in results
            if query_lower in (
                row.get("slot_number") or ""
            ).lower()
            or query_lower in (
                row.get("zone_name") or ""
            ).lower()
            or query_lower in (
                row.get("parking_floor") or ""
            ).lower()
        ]

    if not results:
        return "No matching parking slots found."

    formatted_results = []

    for row in results:
        formatted_results.append(
            f"""
Slot: {row.get('slot_number', 'Unknown')}
Status: {row.get('status', 'Unknown')}
Zone: {row.get('zone_name', 'Unknown')}
Floor: {row.get('parking_floor', 'Unknown')}
"""
        )

    return "\n".join(formatted_results)
