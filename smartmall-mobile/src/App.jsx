import { useEffect, useState } from "react";
import api from "./api/axios";
import FindYourCar from "./FindYourCar";
import "./ShopNavigation.css";
import Chatbot from "./Chatbot";

// Floor IDs and canvas sizes match the new kiosk configuration.
const FLOOR_MAPS = {
  1: {
    name: "Ground floor",
    image: "/maps/FLOOR_DEMARCATE_-_GROUND_FLOOR.svg",
    width: 1058,
    height: 1346,
  },

  2: {
    name: "Level 1",
    image: "/maps/FLOOR_DEMARCATE_-_FIRST_FLOOR.svg",
    width: 1047,
    height: 1390,
  },
};

// Keep route order, including routes that return to an earlier floor.
function splitRouteByFloor(path) {
  const segments = [];

  for (const node of path) {
    const previousSegment = segments[segments.length - 1];

    if (
      !previousSegment ||
      previousSegment.floorId !== node.floorId
    ) {
      segments.push({
        floorId: node.floorId,
        nodes: [node],
      });
    } else {
      previousSegment.nodes.push(node);
    }
  }

  return segments;
}


// Generate turn-by-turn navigation instructions
function generateTurnInstructions(nodes) {

  const instructions = [];

  if (nodes.length < 2) {
    return ["You are already here."];
  }

  instructions.push("Head straight ahead");

  const turnThresholdDegrees = 25;

  for (let i = 1; i < nodes.length - 1; i++) {

    const prev = nodes[i - 1];
    const curr = nodes[i];
    const next = nodes[i + 1];

    // Calculate movement direction
    const v1 = {
      x: curr.x - prev.x,
      y: curr.y - prev.y
    };

    const v2 = {
      x: next.x - curr.x,
      y: next.y - curr.y
    };

    // Calculate angle between two directions
    const cross = v1.x * v2.y - v1.y * v2.x;

    const dot = v1.x * v2.x + v1.y * v2.y;

    const angleDeg =
      Math.atan2(cross, dot) * 180 / Math.PI;

    // Ignore small direction changes
    if (Math.abs(angleDeg) < turnThresholdDegrees) {
      continue;
    }

    // Identify left or right turn
    const direction = angleDeg > 0 ? "right" : "left";

    instructions.push(`Turn ${direction}`);
  }

  instructions.push("Continue to the destination");

  return instructions;
}


function buildSmoothRoute(nodes, cornerRadius = 18) {

  if (!nodes || nodes.length < 2) return "";

  if (nodes.length === 2) {
    return `M ${nodes[0].x} ${nodes[0].y}
            L ${nodes[1].x} ${nodes[1].y}`;
  }

  let path = `M ${nodes[0].x} ${nodes[0].y}`;

  for (let i = 1; i < nodes.length - 1; i++) {

    const prev = nodes[i - 1];
    const curr = nodes[i];
    const next = nodes[i + 1];

    const distance = (a, b) =>
      Math.hypot(b.x - a.x, b.y - a.y);

    const pointTowards = (from, to, distance) => {
      const total = Math.hypot(
        to.x - from.x,
        to.y - from.y
      );

      if (total === 0) return from;

      const t = distance / total;

      return {
        x: from.x + (to.x - from.x) * t,
        y: from.y + (to.y - from.y) * t
      };
    };

    const d1 = distance(curr, prev);
    const d2 = distance(curr, next);

    const radius = Math.min(
      cornerRadius,
      d1 / 2,
      d2 / 2
    );

    const before = pointTowards(curr, prev, radius);
    const after = pointTowards(curr, next, radius);

    path += ` L ${before.x} ${before.y}`;
    path += ` Q ${curr.x} ${curr.y} ${after.x} ${after.y}`;
  }

  const last = nodes[nodes.length - 1];

  path += ` L ${last.x} ${last.y}`;

  return path;
}

// Generate directional arrows along the route
function getRouteArrows(nodes, arrowCount = 5) {
  if (!nodes || nodes.length < 2) return [];

  const arrows = [];

  const totalSegments = nodes.length - 1;
  const count = Math.min(arrowCount, totalSegments);

  for (let i = 0; i < count; i++) {
    const index = Math.floor(
      ((i + 0.5) / count) * totalSegments
    );

    const start = nodes[index];
    const end = nodes[index + 1];

    const angle =
      Math.atan2(end.y - start.y, end.x - start.x) *
      (180 / Math.PI);

    arrows.push({
      x: (start.x + end.x) / 2,
      y: (start.y + end.y) / 2,
      angle,
    });
  }

  return arrows;
}


export default function App() {

    // Read query parameters from the current URL.
    const params = new URLSearchParams(window.location.search);

    // Open the parking information page.
    if (params.get("mode") === "find-car") {
        return <FindYourCar />;
    }

    // Open the AI chatbot page.
    if (params.get("mode") === "chatbot") {
        return <Chatbot />;
    }

    // Otherwise, display the existing navigation page.
    return <ShopNavigation />;
}

function ShopNavigation() {
  const [status, setStatus] = useState("Loading navigation...");
  const [route, setRoute] = useState([]);
  const [segmentIndex, setSegmentIndex] = useState(0);

  useEffect(() => {
    const controller = new AbortController();

    async function loadRoute() {
      const params = new URLSearchParams(window.location.search);

      const startNodeId = Number(params.get("startNode"));
      const destinationId = Number(params.get("destNode"));

      if (
        !Number.isInteger(startNodeId) ||
        startNodeId <= 0 ||
        !Number.isInteger(destinationId) ||
        destinationId <= 0
      ) {
        setStatus(
          "Invalid navigation link. Please scan the kiosk QR code again."
        );

        return;
      }

      try {
        if (!import.meta.env.VITE_API_BASE_URL) {
          throw new Error(
            "API URL is missing. Set VITE_API_BASE_URL and restart Vite."
          );
        }

        const response = await api.get("/Map/route", {
          params: {
            startId: startNodeId,
            destNode: destinationId,
          },
          signal: controller.signal,
        });

        const path = response.data;

        if (!Array.isArray(path) || path.length === 0) {
          throw new Error("No route found.");
        }

        // Check that every route point can be displayed.
        for (const node of path) {
          if (!FLOOR_MAPS[node.floorId]) {
            throw new Error(
              `No map is configured for floor ${node.floorId}.`
            );
          }

          if (
            !Number.isFinite(node.x) ||
            !Number.isFinite(node.y)
          ) {
            throw new Error(
              "The route contains invalid map coordinates."
            );
          }
        }

        setRoute(path);
        setSegmentIndex(0);
        setStatus("Navigation route loaded successfully!");
      } catch (error) {
        // Ignore an unfinished request when the component is removed.
        if (controller.signal.aborted) return;

        const body = error.response?.data;

        const message =
          typeof body === "string"
            ? body
            : body?.message || error.message;

        setRoute([]);
        setStatus(`Failed to load route: ${message}`);
      }
    }

    loadRoute();

    return () => controller.abort();
  }, []);

  const segments = splitRouteByFloor(route);
  const segment = segments[segmentIndex];


  // Generate instructions for the current floor
  const instructions = segment
    ? generateTurnInstructions(segment.nodes)
    : [];

  const floor = segment
    ? FLOOR_MAPS[segment.floorId]
    : null;

  const isFirstSegment = segmentIndex === 0;
  const isLastSegment = segmentIndex === segments.length - 1;

  const nextSegment = segments[segmentIndex + 1];
  const destination = route[route.length - 1];

  const params = new URLSearchParams(window.location.search);
const shopName = params.get("shop");

  const start = segment?.nodes[0];
  const end = segment?.nodes[segment.nodes.length - 1];

 
return (
  <main className="navigation-page">

    <h1>SmartMall Navigation</h1>

    <p className="navigation-status" role="status">
      {status}
    </p>

    {segment && floor && (
      <>
        <h2>Route to {shopName || destination.name}</h2>

        <div className="navigation-layout">

          {/* LEFT SIDE - FLOOR MAP */}
          <div className="map-panel">

            <p className="navigation-step">
              {floor.name}
            </p>

            <svg
              className="navigation-map"
              viewBox={`0 0 ${floor.width} ${floor.height}`}
              role="img"
              aria-label={`Navigation route on ${floor.name}`}
            >

              {/* Floor map */}
              <image
                href={floor.image}
                x="0"
                y="0"
                width={floor.width}
                height={floor.height}
                preserveAspectRatio="xMidYMid meet"
              />


              {/* Smooth blue route line */}
              {segment.nodes.length > 1 && (
                <>
                  <path
                    d={buildSmoothRoute(segment.nodes, 18)}
                    fill="none"
                    stroke="#0066ff"
                    strokeWidth="6"
                    strokeLinecap="round"
                    strokeLinejoin="round"
                  />

                  {/* Directional arrows */}
                  {getRouteArrows(segment.nodes, 5).map((arrow, index) => (
                    <path
                      key={index}
                      d="M -7 -6 L 0 0 L -7 6"
                      transform={`translate(${arrow.x}, ${arrow.y}) rotate(${arrow.angle})`}
                      fill="none"
                      stroke="white"
                      strokeWidth="3"
                      strokeLinecap="round"
                      strokeLinejoin="round"
                    />
                  ))}
                </>
              )}
              {/* Moving blue dot */}
              {segment.nodes.length > 1 && (
                <circle
                  r="7"
                  fill="#0066ff"
                  stroke="white"
                  strokeWidth="3"
                >
                  <animateMotion
                    dur="5s"
                    repeatCount="indefinite"
                    path={buildSmoothRoute(segment.nodes, 18)}
                  />
                </circle>
              )}

              {/* Starting point */}
              <circle
                cx={start.x}
                cy={start.y}
                r="10"
                fill={isFirstSegment ? "green" : "#0066ff"}
                stroke="white"
                strokeWidth="3"
              />

              {/* Destination / Floor connection */}
              <circle
                cx={end.x}
                cy={end.y}
                r="12"
                fill={isLastSegment ? "red" : "#7c3aed"}
                stroke="white"
                strokeWidth="3"
              />

            </svg>

            <p className="navigation-legend">
              Green — Starting point · Blue — Route ·
              Purple — Floor connection · Red — Destination
            </p>

          </div>


          {/* RIGHT SIDE - ROUTE INSTRUCTIONS */}
          <div className="route-panel">

            <h2>Your Route</h2>

            <p className="navigation-step">
              Step {segmentIndex + 1} of {segments.length}
            </p>

            {/* Turn-by-turn instructions */}
            <div className="route-instructions">

              {instructions.map((instruction, index) => (

                <div
                  className={`route-instruction-item ${
                    index === 0 ? "active" : ""
                  }`}
                  key={index}
                >

                  <span className="instruction-number">
                    {index + 1}
                  </span>

                  <p>{instruction}</p>

                </div>

              ))}

            </div>

            {/* Floor information */}
            {isLastSegment ? (
              <p className="navigation-instruction">
                Arrive at {shopName || destination.name}
              </p>
            ) : (
              <p className="navigation-instruction">
                After this floor, continue to{" "}
                {FLOOR_MAPS[nextSegment.floorId].name}.
              </p>
            )}

            {route.length === 1 && (
              <p>You are already at the destination.</p>
            )}

            {/* Navigation controls */}
            <div className="navigation-controls">

              <button
                type="button"
                disabled={isFirstSegment}
                onClick={() => setSegmentIndex(segmentIndex - 1)}
              >
                Previous step
              </button>

              <button
                type="button"
                disabled={isLastSegment}
                onClick={() => setSegmentIndex(segmentIndex + 1)}
              >
                Next step
              </button>

            </div>

          </div>

        </div>
      </>
    )}

  </main>
);

} 