// The existing Worker owns admission, rate limits and the room namespace.
export default {
  fetch(request, env) {
    return env.ROOMS.fetch(request);
  }
};
