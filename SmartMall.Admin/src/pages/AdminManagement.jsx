
import { useEffect, useState } from 'react'
import api from '../services/api'

const initialForm = {
  fullName: '',
  email: '',
  password: '',
  roles: []
}

function AdminManagement() {
  const [admins, setAdmins] = useState([])
  const [availableRoles, setAvailableRoles] = useState([])

  const [form, setForm] = useState(initialForm)

  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)

  const [showForm, setShowForm] = useState(false)

  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')

  // Load admins and roles
  const loadData = async () => {
    try {
      setLoading(true)
      setError('')

      const [adminsResponse, rolesResponse] = await Promise.all([
        api.get('/admins'),
        api.get('/roles')
      ])

      setAdmins(adminsResponse.data)

      // Remove the old misspelled duplicate role
      const validRoles = rolesResponse.data.filter(
        role => role.name !== 'MarketngManager'
      )

      setAvailableRoles(validRoles)
    } catch (err) {
      setError(
        err.response?.data?.message ||
        'Failed to load admin information.'
      )
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    loadData()
  }, [])

  // Handle input changes
  const handleChange = (e) => {
    const { name, value } = e.target

    setForm(previous => ({
      ...previous,
      [name]: value
    }))
  }

  // Handle role selection
  const handleRoleChange = (roleName) => {
    setForm(previous => {
      const alreadySelected = previous.roles.includes(roleName)

      return {
        ...previous,
        roles: alreadySelected
          ? previous.roles.filter(role => role !== roleName)
          : [...previous.roles, roleName]
      }
    })
  }

  // Open create form
  const handleCreateClick = () => {
    setForm({ ...initialForm })
    setError('')
    setSuccess('')
    setShowForm(true)
  }

  // Cancel create form
  const handleCancel = () => {
    setShowForm(false)
    setForm({ ...initialForm })
    setError('')
  }

  // Create admin
  const handleSubmit = async (e) => {
    e.preventDefault()

    setSaving(true)
    setError('')
    setSuccess('')

    try {
      await api.post('/admins', {
        fullName: form.fullName.trim(),
        email: form.email.trim(),
        password: form.password,
        roles: form.roles
      })

      setSuccess('Admin account created successfully!')

      setShowForm(false)
      setForm({ ...initialForm })

      await loadData()
    } catch (err) {
      setError(
        err.response?.data?.message ||
        'Failed to create admin account.'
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
            Admin Management
          </h1>

          <p className="dashboard-subtitle">
            Manage administrator accounts and assign system roles.
          </p>
        </div>

        <button
          type="button"
          className="create-admin-button"
          onClick={handleCreateClick}
        >
          + Create New Admin
        </button>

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

      {/* Create Admin Form */}
      {showForm && (
        <section className="admin-form">

          <h2>Create New Admin</h2>

          <form onSubmit={handleSubmit}>

            <label htmlFor="admin-fullname">
              Full Name
            </label>

            <input
              id="admin-fullname"
              type="text"
              name="fullName"
              value={form.fullName}
              onChange={handleChange}
              placeholder="Enter full name"
              required
            />

            <label htmlFor="admin-email">
              Email Address
            </label>

            <input
              id="admin-email"
              type="email"
              name="email"
              value={form.email}
              onChange={handleChange}
              placeholder="Enter email address"
              required
            />

            <label htmlFor="admin-password">
              Password
            </label>

            <input
                id="admin-password"
                type="password"
                name="password"
                value={form.password}
                onChange={handleChange}
                placeholder="Enter temporary password (minimum 12 characters)"
                minLength={12}
                required
/>

            <label>
              Assign Roles
            </label>

            {availableRoles.length === 0 ? (
              <p className="dashboard-message">
                No roles available.
              </p>
            ) : (
              <div className="role-checkboxes">

                {availableRoles
                  .filter(role => role.name !== 'MallOwner')
                  .map(role => (
                    <label key={role.id}>

                      <input
                        type="checkbox"
                        checked={form.roles.includes(role.name)}
                        onChange={() => handleRoleChange(role.name)}
                      />

                      {role.name}

                    </label>
                  ))}

              </div>
            )}

            <div className="admin-form-actions">

              <button
                type="button"
                className="admin-cancel-button"
                onClick={handleCancel}
                disabled={saving}
              >
                Cancel
              </button>

              <button
                type="submit"
                disabled={saving || form.roles.length === 0}
              >
                {saving ? 'Creating...' : 'Create Admin'}
              </button>

            </div>

          </form>

        </section>
      )}

      {/* Admin List */}
      <div className="admin-list-heading">
        <h2>All Administrators</h2>
        <span>{admins.length} admins</span>
      </div>

      {loading ? (
        <p className="dashboard-message">
          Loading administrators...
        </p>
      ) : admins.length === 0 ? (
        <p className="dashboard-message">
          No administrator accounts found.
        </p>
      ) : (

        <div className="admin-table-container">

          <table className="admin-table">

            <thead>
              <tr>
                <th>Full Name</th>
                <th>Email Address</th>
                <th>Assigned Roles</th>
                <th>Status</th>
              </tr>
            </thead>

            <tbody>

              {admins.map(admin => (

                <tr key={admin.id}>

                  <td>
                    <strong>{admin.fullName}</strong>
                  </td>

                  <td>{admin.email}</td>

                  <td>
                    <div className="admin-role-list">
                      {admin.roles?.length > 0
                        ? admin.roles.join(', ')
                        : 'No roles assigned'}
                    </div>
                  </td>

                  <td>
                    <span
                      className={
                        admin.isActive
                          ? 'status-active'
                          : 'status-inactive'
                      }
                    >
                      {admin.isActive ? 'Active' : 'Inactive'}
                    </span>
                  </td>

                </tr>

              ))}

            </tbody>

          </table>

        </div>

      )}

    </div>
  )
}

export default AdminManagement
