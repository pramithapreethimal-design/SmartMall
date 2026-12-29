
import { useEffect, useState } from 'react'
import api from '../services/api'

const initialForm = {
  name: '',
  description: '',
  imageUrl: '',
  unitNumber: '',
  floorId: '',
  categoryId: '',
  mapNodeId: '',
  openTime: '',
  closeTime: '',
  hotlineNumber: ''
}

function ShopsManagement() {
  const [shops, setShops] = useState([])
  const [form, setForm] = useState(initialForm)
  const [showForm, setShowForm] = useState(false)
  const [selectedShop, setSelectedShop] = useState(null)

  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)

  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')

  // Load shops from Admin API
  const fetchShops = async () => {
    try {
      setLoading(true)
      setError('')

      const response = await api.get('/shops')
      setShops(response.data)
    } catch (err) {
      setError(
        err.response?.data?.message ||
        'Failed to load shops. Please try again.'
      )
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    fetchShops()
  }, [])

  // Handle form changes
  const handleChange = (e) => {
    const { name, value } = e.target

    setForm((previous) => ({
      ...previous,
      [name]: value
    }))
  }

  // Open Add Shop form
  const handleAddShop = () => {
    setSelectedShop(null)
    setForm({ ...initialForm })
    setError('')
    setSuccess('')
    setShowForm(true)
  }

  // Open Edit Shop form and load existing values
  const handleEditShop = (shop) => {
    setSelectedShop(shop)

    setForm({
      name: shop.name ?? shop.Name ?? '',
      description: shop.description ?? shop.Description ?? '',
      imageUrl: shop.imageUrl ?? shop.ImageUrl ?? '',
      unitNumber: shop.unitNumber ?? shop.UnitNumber ?? '',
      floorId: String(shop.floorId ?? shop.FloorId ?? ''),
      categoryId: String(shop.categoryId ?? shop.CategoryId ?? ''),
      mapNodeId: String(shop.mapNodeId ?? shop.MapNodeId ?? ''),
      openTime: String(shop.openTime ?? shop.OpenTime ?? '').substring(0, 5),
      closeTime: String(shop.closeTime ?? shop.CloseTime ?? '').substring(0, 5),
      hotlineNumber: shop.hotlineNumber ?? shop.HotlineNumber ?? ''
    })

    setError('')
    setSuccess('')
    setShowForm(true)
  }

  // Cancel Add/Edit form
  const handleCancel = () => {
    setShowForm(false)
    setSelectedShop(null)
    setForm({ ...initialForm })
    setError('')
  }

  // Submit Add or Update request
  const handleSubmit = async (e) => {
    e.preventDefault()

    setSaving(true)
    setError('')
    setSuccess('')

    const shopData = {
      name: form.name.trim(),
      description: form.description.trim(),
      imageUrl: form.imageUrl.trim(),
      unitNumber: form.unitNumber.trim(),
      floorId: Number(form.floorId),
      categoryId: Number(form.categoryId),
      mapNodeId: form.mapNodeId
        ? Number(form.mapNodeId)
        : null,
      openTime: form.openTime,
      closeTime: form.closeTime,
      hotlineNumber: form.hotlineNumber.trim()
    }

    try {
      if (selectedShop) {
        const shopId = selectedShop.id ?? selectedShop.Id

        await api.put(`/shops/${shopId}`, shopData)
        setSuccess('Shop updated successfully!')
      } else {
        await api.post('/shops', shopData)
        setSuccess('Shop added successfully!')
      }

      await fetchShops()

      setShowForm(false)
      setSelectedShop(null)
      setForm({ ...initialForm })
    } catch (err) {
      setError(
        err.response?.data?.message ||
        'Something went wrong. Please try again.'
      )
    } finally {
      setSaving(false)
    }
  }

  return (
    <div className="dashboard-content">

      {/* Page Header */}
      <div className="admin-page-header">
        <div>
          <h1 className="dashboard-title">
            Shops Management
          </h1>

          <p className="dashboard-subtitle">
            View, add and update shopping mall stores.
          </p>
        </div>

        <div className="shops-header-actions">
          <button
            type="button"
            className="create-admin-button"
            onClick={handleAddShop}
          >
            + Add New Shop
          </button>
        </div>
      </div>

      {/* Success Message */}
      {success && (
        <p className="admin-success">
          {success}
        </p>
      )}

      {/* Error Message */}
      {error && (
        <p className="admin-error">
          {error}
        </p>
      )}

      {/* Add / Edit Form */}
      {showForm && (
        <section className="shop-form-section">

          <h2>
            {selectedShop ? 'Edit Shop' : 'Add New Shop'}
          </h2>

          <form onSubmit={handleSubmit}>

            <div className="shop-form-grid">

              <div className="shop-form-group">
                <label htmlFor="shop-name">Shop Name *</label>
                <input
                  id="shop-name"
                  type="text"
                  name="name"
                  value={form.name}
                  onChange={handleChange}
                  placeholder="Enter shop name"
                  maxLength={150}
                  required
                />
              </div>

              <div className="shop-form-group">
                <label htmlFor="shop-unit">Unit Number *</label>
                <input
                  id="shop-unit"
                  type="text"
                  name="unitNumber"
                  value={form.unitNumber}
                  onChange={handleChange}
                  placeholder="Example: G-12"
                  required
                />
              </div>

              <div className="shop-form-group shop-description-group">
                <label htmlFor="shop-description">Description</label>
                <textarea
                  id="shop-description"
                  name="description"
                  value={form.description}
                  onChange={handleChange}
                  placeholder="Enter shop description"
                  rows={3}
                  maxLength={1000}
                />
              </div>

              <div className="shop-form-group">
                <label htmlFor="shop-image">Image URL</label>
                <input
                  id="shop-image"
                  type="text"
                  name="imageUrl"
                  value={form.imageUrl}
                  onChange={handleChange}
                  placeholder="Enter image URL"
                />
              </div>

              <div className="shop-form-group">
                <label htmlFor="shop-floor">Floor ID *</label>
                <input
                  id="shop-floor"
                  type="number"
                  name="floorId"
                  value={form.floorId}
                  onChange={handleChange}
                  min="1"
                  required
                />
              </div>

              <div className="shop-form-group">
                <label htmlFor="shop-category">Category ID *</label>
                <input
                  id="shop-category"
                  type="number"
                  name="categoryId"
                  value={form.categoryId}
                  onChange={handleChange}
                  min="1"
                  required
                />
              </div>

              <div className="shop-form-group">
                <label htmlFor="shop-map-node">Map Node ID</label>
                <input
                  id="shop-map-node"
                  type="number"
                  name="mapNodeId"
                  value={form.mapNodeId}
                  onChange={handleChange}
                  min="1"
                  placeholder="Optional"
                />
              </div>

              <div className="shop-form-group">
                <label htmlFor="shop-open-time">Opening Time</label>
                <input
                  id="shop-open-time"
                  type="time"
                  name="openTime"
                  value={form.openTime}
                  onChange={handleChange}
                />
              </div>

              <div className="shop-form-group">
                <label htmlFor="shop-close-time">Closing Time</label>
                <input
                  id="shop-close-time"
                  type="time"
                  name="closeTime"
                  value={form.closeTime}
                  onChange={handleChange}
                />
              </div>

              <div className="shop-form-group">
                <label htmlFor="shop-hotline">Hotline Number</label>
                <input
                  id="shop-hotline"
                  type="text"
                  name="hotlineNumber"
                  value={form.hotlineNumber}
                  onChange={handleChange}
                  placeholder="Enter hotline number"
                />
              </div>

            </div>

            <div className="shop-form-actions">

              <button
                type="button"
                className="admin-secondary-button"
                onClick={handleCancel}
                disabled={saving}
              >
                Cancel
              </button>

              <button
                type="submit"
                className="admin-primary-button"
                disabled={saving}
              >
                {saving
                  ? 'Saving...'
                  : selectedShop
                    ? 'Update Shop'
                    : 'Add Shop'}
              </button>

            </div>
          </form>
        </section>
      )}

      {/* Shops List */}
      <div className="shops-list-heading">
        <h2>All Shops</h2>
        <span>{shops.length} shops</span>
      </div>

      {loading ? (
        <p className="dashboard-message">
          Loading shops...
        </p>
      ) : shops.length === 0 ? (
        <p className="dashboard-message">
          No shops found.
        </p>
      ) : (
        <div className="shops-grid">

          {shops.map((shop) => {
            const shopId = shop.id ?? shop.Id
            const shopName = shop.name ?? shop.Name
            const imageUrl = shop.imageUrl ?? shop.ImageUrl

            return (
              <div className="shop-card" key={shopId}>

                {imageUrl && (
                  <img
                    className="shop-image"
                    src={imageUrl}
                    alt={shopName}
                    onError={(e) => {
                      e.currentTarget.style.display = 'none'
                    }}
                  />
                )}

                <div className="shop-card-content">

                  <h2>{shopName}</h2>

                  <p>
                    {(shop.description ?? shop.Description) ||
                      'No description available.'}
                  </p>

                  <div className="shop-details">

                    <span>
                      <strong>Unit:</strong>{' '}
                      {shop.unitNumber ?? shop.UnitNumber}
                    </span>

                    <span>
                      <strong>Floor ID:</strong>{' '}
                      {shop.floorId ?? shop.FloorId}
                    </span>

                    <span>
                      <strong>Category ID:</strong>{' '}
                      {shop.categoryId ?? shop.CategoryId}
                    </span>

                    <span>
                      <strong>Opening:</strong>{' '}
                      {shop.openTime ?? shop.OpenTime ?? 'N/A'}
                    </span>

                    <span>
                      <strong>Closing:</strong>{' '}
                      {shop.closeTime ?? shop.CloseTime ?? 'N/A'}
                    </span>

                    <span>
                      <strong>Hotline:</strong>{' '}
                      {shop.hotlineNumber ?? shop.HotlineNumber ?? 'N/A'}
                    </span>

                  </div>

                  <div className="shop-card-actions">
                    <button
                      type="button"
                      className="admin-primary-button"
                      onClick={() => handleEditShop(shop)}
                    >
                      Edit Shop
                    </button>
                  </div>

                </div>
              </div>
            )
          })}

        </div>
      )}

    </div>
  )
}

export default ShopsManagement
