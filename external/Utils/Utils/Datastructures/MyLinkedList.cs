using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Utils.Datastructures
{
	public class MyLinkedListNode<T>
	{
		public T data;
		public MyLinkedListNode<T> next;
		public MyLinkedListNode<T> prev;
		public MyLinkedListNode(T data, MyLinkedListNode<T> prev, MyLinkedListNode<T> next)
		{
			this.data = data;
			this.next = next;
			this.prev = prev;
		}
		public MyLinkedListNode<T> InsertAfter(T data)
		{
			var newNode = new MyLinkedListNode<T>(data, this, this.next);
			this.next.prev = newNode;
			this.next = newNode;
			return this.next;
		}
		public void ReinsertNode()
		{
			this.prev.next = this;
			this.next.prev = this;
		}
		public void Disconnect()
		{
			this.prev.next = this.next;
			this.next.prev = this.prev;
		}
	}
	public class MyLinkedListEnumerator<T> : IEnumerator<MyLinkedListNode<T>>
	{
		private MyLinkedList<T> list;
		public MyLinkedListNode<T> Current { get; protected set; }

		public MyLinkedListEnumerator(MyLinkedList<T> list)
		{
			this.Current = list.head;
			this.list = list;
		}


		object IEnumerator.Current => this.Current;

		public void Dispose()
		{

		}

		public bool MoveNext()
		{
			Current = Current.next;
			return Current != list.tail;
		}

		public void Reset()
		{
			Current = list.head;
		}
	}
	public class MyLinkedList<T> : IEnumerable<MyLinkedListNode<T>>
	{
		public MyLinkedListNode<T> head;
		public MyLinkedListNode<T> tail;
		public MyLinkedList()
		{
			this.head = new MyLinkedListNode<T>(default(T), null, null);
			this.tail = new MyLinkedListNode<T>(default(T), head, null);
			this.head.next = tail;
		}
		public MyLinkedList(IEnumerable<T> items) : this()
		{
			AddRange(items);
		}
		public override string ToString()
		{
			var sb = new StringBuilder();
			var node = head.next;
			while (node != tail)
			{
				sb.Append(node.data);
				sb.Append(" ");
				node = node.next;
			}
			return sb.ToString();
		}
		public void AddRange(IEnumerable<T> items)
		{
			var node = head;
			foreach (T item in items)
			{
				node = node.InsertAfter(item);
			}
		}

		public IEnumerator<MyLinkedListNode<T>> GetEnumerator()
		{
			return new MyLinkedListEnumerator<T>(this);
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			throw new NotImplementedException();
		}

		public bool IsEmpty() => head.next == tail;
	}
}