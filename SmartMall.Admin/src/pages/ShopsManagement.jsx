
import { useEffect, useState } from 'react'
import api from '../services/api'

function ShopsManagement() {
  const [shops, setShops] = useState([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    const fetchShops = async () => {
      try {
        setLoading(true)
        setError('')

        const response = await api.get('/shops')
        setShops(response.data)
      } catch (err) {
        setError(
          err.response?.data?.message ||
          'Unable to load shops. Please try again.'
        )
      } finally {
        setLoading(false)
      }
    }

    fetchShops()
  }, [])

  if (loading) {
    return (
      <main className="dashboard-content">
        <h1 className="dashboard-title">Shops Management</h1>
        <p>Loading shops...</p>
      </main>
    )
  }

  return (
    <main className="dashboard-content">
      <div className="admin-page-header">
        <div>
          <h1 className="dashboard-title">Shops Management</h1>
          <p className="dashboard-subtitle">
            Manage shops registered in SmartMall.
          </p>
        </div>

        <span>{shops.length} shops</span>
      </div>

      {error && <p className="admin-error">{error}</p>}

      {!error && shops.length === 0 && (
        <p>No shops found.</p>
      )}

      <div className="shops-grid">
        {shops.map(shop => (
          <article className="shop-card" key={shop.id}>
            {shop.imageUrl && (
              <img
                src={shop.imageUrl}
                alt={shop.name}
                className="shop-image"
              />
            )}

            <div className="shop-card-content">
              <h2>{shop.name}</h2>

              <p>{shop.description}</p>

              <div className="shop-details">
                <span>
                  <strong>Unit:</strong> {shop.unitNumber || 'N/A'}
                </span>

                <span>
                  <strong>Floor:</strong> {shop.floorId}
                </span>

                <span>
                  <strong>Opening:</strong> {shop.openTime || 'N/A'}
                </span>

                <span>
                  <strong>Closing:</strong> {shop.closeTime || 'N/A'}
                </span>

                <span>
                  <strong>Hotline:</strong> {shop.hotlineNumber || 'N/A'}
                </span>
              </div>
            </div>
          </article>
        ))}
      </div>
    </main>
  )
}

export default ShopsManagement
