import { createRouter, createWebHistory } from 'vue-router'
import HomeView from '../views/HomeView.vue'

const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/', component: HomeView },
    {
      path: '/project/:id',
      component: () => import('../views/ProjectView.vue'),
    },
    {
      path: '/review/:token',
      component: () => import('../views/ReviewView.vue'),
    },
  ],
})

export default router
