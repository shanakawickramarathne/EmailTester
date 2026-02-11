/** @type {import('tailwindcss').Config} */
module.exports = {
  darkMode: 'class',
  content: [
    './Pages/**/*.cshtml',
    './Views/**/*.cshtml',
    './wwwroot/**/*.js'
  ],
  theme: {
    extend: {
      colors: {
        primary: '#135bec',
        'background-light': '#f6f6f8',
        'background-dark': '#101622',
        'border-dark': '#1e293b'
      },
      fontFamily: {
        display: ['Inter', 'system-ui', 'sans-serif']
      },
      boxShadow: {
        card: '0 10px 40px rgba(0,0,0,0.35)'
      }
    }
  },
  plugins: [
    require('@tailwindcss/forms')
  ]
}
