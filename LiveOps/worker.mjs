import {api} from './api.mjs'
export class Schedule {
  constructor(state,env){this.state=state;this.env=env}
  fetch(request){
    return this.state.blockConcurrencyWhile(()=>api(request,this.state.storage,this.env.ADMIN_TOKEN))
  }
}
export default {
  fetch(request,env){return env.SCHEDULE.get(env.SCHEDULE.idFromName('main')).fetch(request)}
}
