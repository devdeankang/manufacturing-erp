create or replace function public.pg_inventory_manual_adjust(
  p_request_id text,
  p_base_date date,
  p_wh_cd text,
  p_item_code text,
  p_delta_qty numeric,
  p_worker text,
  p_expected_version integer default null,
  p_reason text default null,
  p_note text default null,
  p_client_id text default null
)
returns table(
  ok boolean,
  duplicated boolean,
  snapshot_id text,
  qty numeric,
  version integer
)
language plpgsql
as $$
declare
  v_exists boolean;
  v_qty numeric;
  v_ver integer;
begin
  if p_request_id is null or length(trim(p_request_id)) = 0 then
    raise exception 'request_id is required';
  end if;

  if p_wh_cd is null or length(trim(p_wh_cd)) = 0 then
    raise exception 'wh_cd is required';
  end if;

  if p_item_code is null or length(trim(p_item_code)) = 0 then
    raise exception 'item_code is required';
  end if;

  if p_worker is null or length(trim(p_worker)) = 0 then
    raise exception 'worker is required';
  end if;

  -- 1) 멱등성: request_id 이미 처리됐는지 확인
  select exists(
    select 1 from public.manual_inventory_adjustment
     where request_id = p_request_id
  ) into v_exists;

  if v_exists then
    select s.qty, s.version
      into v_qty, v_ver
      from public.inventory_snapshot s
     where s.base_date = p_base_date
       and s.wh_cd = p_wh_cd
       and s.item_code = p_item_code;

    return query
    select true, true, null::text, coalesce(v_qty, 0), coalesce(v_ver, 0);
    return;
  end if;

  -- 2) snapshot row가 없으면 생성(초기)
  insert into public.inventory_snapshot(base_date, wh_cd, item_code, qty, version)
  values (p_base_date, p_wh_cd, p_item_code, 0, 0)
  on conflict (base_date, wh_cd, item_code) do nothing;

  -- 3) version 기반 UPDATE 강제 (중요: s.qty / s.version 으로 명시)
  if p_expected_version is null then
    update public.inventory_snapshot as s
       set qty = s.qty + p_delta_qty,
           version = s.version + 1
     where s.base_date = p_base_date
       and s.wh_cd = p_wh_cd
       and s.item_code = p_item_code
     returning s.qty, s.version into v_qty, v_ver;
  else
    update public.inventory_snapshot as s
       set qty = s.qty + p_delta_qty,
           version = s.version + 1
     where s.base_date = p_base_date
       and s.wh_cd = p_wh_cd
       and s.item_code = p_item_code
       and s.version = p_expected_version
     returning s.qty, s.version into v_qty, v_ver;

    if not found then
      raise exception using
        message = 'VERSION_CONFLICT:' || (
          select row_to_json(x)::text
          from (
            select base_date, wh_cd, item_code, qty, version
              from public.inventory_snapshot
             where base_date = p_base_date
               and wh_cd = p_wh_cd
               and item_code = p_item_code
          ) x
        );
    end if;
  end if;

  -- 4) manual_adjust append
  insert into public.manual_inventory_adjustment(
    request_id,
    base_date,
    wh_cd,
    item_code,
    delta_qty,
    worker,
    reason,
    note,
    client_id,
    created_at
  )
  values(
    p_request_id,
    p_base_date,
    p_wh_cd,
    p_item_code,
    p_delta_qty,
    p_worker,
    p_reason,
    p_note,
    p_client_id,
    now()
  );

  return query
  select true, false, null::text, v_qty, v_ver;
end;
$$;