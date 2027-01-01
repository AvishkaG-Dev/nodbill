/** The test server. Two halves of the tests can run side by side, each with its own. */
export const server = process.env.API_URL ?? 'http://localhost:5081'
