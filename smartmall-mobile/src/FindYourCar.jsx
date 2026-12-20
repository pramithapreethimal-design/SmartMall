
import { useState } from "react";
import api from "./api/axios";
import "./FindYourCar.css";

export default function FindYourCar() {
  const [licensePlate, setLicensePlate] = useState("");
  const [parkingDetails, setParkingDetails] = useState(null);
  const [error, setError] = useState("");
  const [isSearching, setIsSearching] = useState(false);

  async function handleSubmit(event) {
    event.preventDefault();

    setError("");
    setParkingDetails(null);

    const plate = licensePlate.trim().toUpperCase();

    if (!plate) {
      setError("Please enter your vehicle number plate.");
      return;
    }

    setIsSearching(true);

    try {
      // Send the vehicle number to the live ANPR endpoint.
      const response = await api.post(
        "/Parking/find-car-live",
        {
          licensePlate: plate,
        }
      );

      if (response.data.status === "found") {
        setParkingDetails(response.data);
      } else {
        setError(
          response.data.message ||
            "Your vehicle could not be located. Please try again."
        );
      }
    } catch (requestError) {
      const status = requestError.response?.status;
      const responseData = requestError.response?.data;

      if (status === 404) {
        setError(
          responseData?.message ||
            "Your vehicle was not found. Please try again."
        );
      } else if (status === 503) {
        setError(
          responseData?.message ||
            "ANPR camera service is unavailable."
        );
      } else if (status === 504) {
        setError(
          responseData?.message ||
            "Vehicle search timed out. Please try again."
        );
      } else if (status === 400) {
        setError(
          responseData?.message ||
            "Please enter a valid vehicle number plate."
        );
      } else {
        setError(
          responseData?.message ||
            "Could not look up your vehicle. Please try again."
        );
      }
    } finally {
      setIsSearching(false);
    }
  }

  return (
    <main className="find-car-page">
      <section className="find-car-card">
        <h1>Find Your Car</h1>
        <p>Find where you parked at SmartMall</p>

        <form onSubmit={handleSubmit}>
          <label htmlFor="vehicle-plate">
            Vehicle Number Plate
          </label>

          <input
            id="vehicle-plate"
            name="licensePlate"
            type="text"
            placeholder="ABC-1234"
            autoCapitalize="characters"
            autoComplete="off"
            spellCheck={false}
            value={licensePlate}
            onChange={(event) => setLicensePlate(event.target.value)}
            disabled={isSearching}
          />

          <button type="submit" disabled={isSearching}>
            {isSearching ? "Searching..." : "Find My Car"}
          </button>
        </form>

        {error && <p role="alert">{error}</p>}

        {parkingDetails && (
          <section aria-live="polite">
            <h2>Your Car Location</h2>

            <p>{parkingDetails.message}</p>

            <dl>
              <dt>Vehicle Number Plate</dt>
              <dd>{parkingDetails.licensePlate}</dd>

              <dt>Parking Zone</dt>
              <dd>{parkingDetails.zone}</dd>

              <dt>Camera ID</dt>
              <dd>{parkingDetails.cameraId}</dd>
            </dl>
          </section>
        )}
      </section>
    </main>
  );
}
