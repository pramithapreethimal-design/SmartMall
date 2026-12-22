
import { useEffect, useState } from 'react'
import api from '../services/api'

function AdminManagement() {
  const [admins, setAdmins] = useState([])
  const [availableRoles, setAvailableRoles] = useState([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')
  const [showForm, setShowForm] = useState(false)
  const [saving, setSaving] = useState(false)

  const [form, setForm] = useState({
    email: '',
    fullName: '',
    password: '',
    roles: []
  })

  const loadData = async () => {
    try {
      setLoading(true)
      setError('')

      const [adminsResponse, rolesResponse] = await Promise.all([
        api.get('/admins'),
        api.get('/roles')
      ])

      setAdmins(adminsResponse.data)

      // Exclude the old misspelled duplicate role.
      const validRoles = rolesResponse.data.filter(
        role => role.name !== 'MarketngManager'
      )

      setAvailableRoles(validRoles)
    } catch (err) {
      setError(
        err.response?.data?.message ||
        'Unable to load administrators or roles.'
      )
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    loadData()
  }, [])

  const handleChange = (e) => {
    const { name, value } = e.target

    setForm(previous => ({
      ...previous,
      [name]: value
    }))
  }

  const handleRoleChange = (role) => {
    setForm(previous => ({
      ...previous,
      roles: previous.roles.includes(role)
        ? previous.roles.filter(item => item !== role)
        : [...previous.roles, role]
    }))
  }

  const handleCreate = async (e) => {
    e.preventDefault()

    setSaving(true)
    setError('')
    setSuccess('')

    try {
      await api.post('/admins', form)

      setSuccess('Administrator created successfully!')

      setForm({
        email: '',
        fullName: '',
        password: '',
        roles: []
      })

      setShowForm(false)

      await loadData()
    } catch (err) {
      setError(
        err.response?.data?.message ||
        'Failed to create administrator.'
      )
    } finally {
      setSaving(false)
    }
  }

  return (
    <main className="dashboard-content">
      <div className="admin-page-header">
        <div>
          <h1 className="dashboard-title">Admin Management</h1>
          <p className="dashboard-subtitle">
            Manage SmartMall administrator accounts.
          </p>
        </div>

        <button
          className="create-admin-button"
          onClick={() => setShowForm(!showForm)}
        >
          {showForm ? 'Cancel' : '+ Add Administrator'}
        </button>
      </div>

      {success && <p className="admin-success">{success}</p>}
      {error && <p className="admin-error">{error}</p>}

      {showForm && (
        <form className="admin-form" onSubmit={handleCreate}>
          <h2>Create Administrator</h2>

          <label>Full Name</label>
          <input
            name="fullName"
            value={form.fullName}
            onChange={handleChange}
            required
          />

          <label>Email</label>
          <input
            type="email"
            name="email"
            value={form.email}
            onChange={handleChange}
            required
          />

          <label>Temporary Password</label>
          <input
            type="password"
            name="password"
            value={form.password}
            onChange={handleChange}
            minLength={8}
            required
          />

          <label>Assign Roles</label>

          <div className="role-checkboxes">
            {availableRoles.length === 0 ? (
              <p>No roles available.</p>
            ) : (
              availableRoles.map(role => (
                <label key={role.id}>
                  <input
                    type="checkbox"
                    checked={form.roles.includes(role.name)}
                    onChange={() => handleRoleChange(role.name)}
                  />
                  {role.name}
                </label>
              ))
            )}
          </div>

          <button type="submit" disabled={saving}>
            {saving ? 'Creating...' : 'Create Administrator'}
          </button>
        </form>
      )}

      {loading ? (
        <p>Loading administrators...</p>
      ) : (
        <div className="admin-table-container">
          <table className="admin-table">
            <thead>
              <tr>
                <th>Full Name</th>
                <th>Email</th>
                <th>Roles</th>
                <th>Status</th>
              </tr>
            </thead>

            <tbody>
              {admins.length === 0 ? (
                <tr>
                  <td colSpan="4">No administrators found.</td>
                </tr>
              ) : (
                admins.map(admin => (
                  <tr key={admin.id}>
                    <td>{admin.fullName}</td>
                    <td>{admin.email}</td>
                    <td>
                      {admin.roles?.join(', ') || 'No roles'}
                    </td>
                    <td>
                      <span
                        className={
                          admin.isActive
                            ? 'status-active'
                            : 'status-inactive'
                        }
                      >
                        {admin.isActive ? 'Active' : 'Deactivated'}
                      </span>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      )}
    </main>
  )
}

export default AdminManagement
